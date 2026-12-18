using Osmos.Core.Camera;
using Osmos.Core.Commands;
using Osmos.Core.Events;
using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Patterns;
using Osmos.Core.Physics;
using Osmos.Core.Stage;
using Osmos.Core.States;

namespace Osmos.Core.Engine;

/// <summary>
/// Fixed-step simulation host implementing the physics pipeline from PHYSICS_AND_GAMEPLAY_SPEC §9.
/// lecA_pattern MVC: this is the Model; WPF is the View; queued <see cref="IGameCommand"/>s are Controller actions.
/// </summary>
public sealed class GameEngine
{
    private readonly IOrbFactory _orbFactory;
    private readonly ForceReceptionStageBuilder _f1oBuilder;
    private readonly IPhysicsIntegrator _integrator;
    private readonly IAbsorptionPolicy _absorptionPolicy;
    private readonly BoundaryResolver _boundaryResolver;
    private readonly IGameEventBus _eventBus;
    private readonly Camera2D _camera;
    private readonly Queue<IGameCommand> _commandQueue = new();

    private readonly UniverseConfig _f1oConfig;
    private UniverseConfig _activeConfig;
    private GameWorld _world;
    private IGameState _currentState;
    private StageMode _stageMode = StageMode.F1O;
    private double _accumulator;

    public GameEngine(
        UniverseConfig? config = null,
        IOrbFactory? orbFactory = null,
        IPhysicsIntegrator? integrator = null,
        IAbsorptionPolicy? absorptionPolicy = null,
        BoundaryResolver? boundaryResolver = null,
        IGameEventBus? eventBus = null)
    {
        // F1O always uses course-scale Seed=3080 config (tests / submission path).
        _f1oConfig = config ?? UniverseConfig.F1O;
        _activeConfig = _f1oConfig;
        _orbFactory = orbFactory ?? new DefaultOrbFactory();
        _f1oBuilder = new ForceReceptionStageBuilder(_orbFactory, _f1oConfig);
        _integrator = integrator ?? new VelocityVerletIntegrator();
        _absorptionPolicy = absorptionPolicy ?? new ContinuousAbsorptionPolicy();
        _boundaryResolver = boundaryResolver ?? new BoundaryResolver();
        _eventBus = eventBus ?? new GameEventBus();
        _camera = new Camera2D(_activeConfig);

        _world = _f1oBuilder.Build();
        _currentState = MenuState.Instance;
        _currentState.Enter(this);
    }

    /// <summary>Active mode config (F1O course-scale or Big Random).</summary>
    public UniverseConfig Config => _activeConfig;

    public GameWorld World => _world;

    public IGameState CurrentState => _currentState;

    /// <summary>Active stage variant; Restart rebuilds according to this mode.</summary>
    public StageMode StageMode => _stageMode;

    public double Zoom => _camera.Zoom;

    /// <summary>Shared bijective camera used by WPF aiming and HUD (US-07).</summary>
    public Camera2D Camera => _camera;

    public IGameEventBus EventBus => _eventBus;

    public void EnqueueCommand(IGameCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _commandQueue.Enqueue(command);
    }

    public void Update(double frameDeltaSeconds)
    {
        double clamped = System.Math.Min(System.Math.Max(frameDeltaSeconds, 0.0), Config.MaxFrameDelta);
        _currentState.Update(this, clamped);
    }

    public void TransitionTo(IGameState nextState)
    {
        ArgumentNullException.ThrowIfNull(nextState);
        if (ReferenceEquals(_currentState, nextState))
        {
            return;
        }

        _currentState.Exit(this);
        _currentState = nextState;
        _currentState.Enter(this);
        PublishSnapshot();
    }

    /// <summary>
    /// Selects F1O or Random. Does not rebuild — call <see cref="RebuildStage"/>
    /// (or a state Start/Restart that does). Random rolls a fresh seed on rebuild.
    /// </summary>
    public void SetStageMode(StageMode mode) => _stageMode = mode;

    public void RebuildStage()
    {
        if (_stageMode == StageMode.Random)
        {
            // Big arena (R=4000); Start/Restart always rolls a new layout seed.
            _activeConfig = UniverseConfig.Big with { StageSeed = Random.Shared.Next() };
            _world = new RandomStageBuilder(_orbFactory, _activeConfig).Build();
        }
        else
        {
            _activeConfig = _f1oConfig;
            _world = _f1oBuilder.Build();
        }

        _camera.ApplyConfig(_activeConfig);
        _camera.UpdateFocus(_world.Player?.Position);
        _accumulator = 0.0;
        _commandQueue.Clear();
    }

    /// <summary>WPF viewport resize → keeps Screen↔World bijection correct.</summary>
    public void SetViewport(double width, double height) => _camera.SetViewport(width, height);

    public void ResetAccumulator() => _accumulator = 0.0;

    internal void AdvancePlaying(double frameDeltaSeconds)
    {
        _accumulator += frameDeltaSeconds;
        while (_accumulator >= Config.FixedDt)
        {
            UpdateFixedStep(Config.FixedDt);
            _accumulator -= Config.FixedDt;

            if (!ReferenceEquals(_currentState, PlayingState.Instance))
            {
                break;
            }
        }

        PublishSnapshot();
    }

    /// <summary>
    /// Executes one fixed physics step in the exact order from PHYSICS_AND_GAMEPLAY_SPEC §9.
    /// </summary>
    public void UpdateFixedStep(double dt)
    {
        // 1. Drain input commands
        DrainPlayingCommands();

        // 2. Integrate physics
        _integrator.Step(_world.Orbs, Config, dt);

        // 3. Resolve pairwise absorptions
        _absorptionPolicy.Resolve(_world.Orbs, Config);

        // 4. Resolve boundary absorptions
        _boundaryResolver.Resolve(_world.Orbs, Config);

        // 5. Prune destroyed orbs (emit notifications)
        PruneAndNotify();

        // 6. Evaluate win / lose
        EvaluateWinLose();

        // 7. Snapshot / HUD published by caller after accumulator loop (and on transitions)
    }

    internal void DrainNonGameplayCommands()
    {
        int count = _commandQueue.Count;
        for (int i = 0; i < count; i++)
        {
            IGameCommand command = _commandQueue.Dequeue();
            switch (command)
            {
                case AdjustZoomCommand zoom:
                    ApplyZoom(zoom.WheelNotches);
                    break;
                case StartGameCommand start:
                    SetStageMode(start.Mode);
                    _currentState.Start(this);
                    break;
                case TogglePauseCommand:
                    _currentState.TogglePause(this);
                    break;
                case RestartGameCommand:
                    _currentState.Restart(this);
                    break;
                case ReturnToMenuCommand:
                    _currentState.ReturnToMenu(this);
                    break;
            }
        }
    }

    private void DrainPlayingCommands()
    {
        int count = _commandQueue.Count;
        for (int i = 0; i < count; i++)
        {
            IGameCommand command = _commandQueue.Dequeue();
            switch (command)
            {
                case EjectPropulsionCommand eject:
                    TryEject(eject.WorldTarget);
                    break;
                case AdjustZoomCommand zoom:
                    ApplyZoom(zoom.WheelNotches);
                    break;
                case StartGameCommand start:
                    SetStageMode(start.Mode);
                    _currentState.Start(this);
                    break;
                case TogglePauseCommand:
                    _currentState.TogglePause(this);
                    break;
                case RestartGameCommand:
                    _currentState.Restart(this);
                    break;
                case ReturnToMenuCommand:
                    _currentState.ReturnToMenu(this);
                    break;
            }
        }
    }

    private void TryEject(Vector2D worldTarget)
    {
        if (!ReferenceEquals(_currentState, PlayingState.Instance))
        {
            return;
        }

        PlayerOrb? player = _world.Player;
        if (player is null || player.IsDestroyed)
        {
            return;
        }

        EnemyOrb? ejected = player.TrySplitAndEject(worldTarget, Config, _orbFactory);
        if (ejected is not null)
        {
            _world.AddOrb(ejected);
        }
    }

    private void ApplyZoom(int wheelNotches) => _camera.ApplyWheelNotches(wheelNotches);

    private void PruneAndNotify()
    {
        // Emit absorption-style events for destroyed orbs before removing them.
        for (int i = 0; i < _world.Orbs.Count; i++)
        {
            OrbBase orb = _world.Orbs[i];
            if (orb.IsDestroyed)
            {
                _eventBus.Publish(new OrbAbsorbedEvent(AbsorberId: -1, AbsorbedId: orb.Id, TransferredMass: 0.0));
            }
        }

        _world.PruneDestroyed();
    }

    private void EvaluateWinLose()
    {
        if (!ReferenceEquals(_currentState, PlayingState.Instance))
        {
            return;
        }

        PlayerOrb? player = _world.Player;
        if (player is null || player.IsDestroyed || player.Radius <= Config.MinAliveRadius)
        {
            TransitionTo(DefeatState.Instance);
            return;
        }

        if (player.Radius >= Config.VictoryRadius)
        {
            TransitionTo(VictoryState.Instance);
        }
    }

    public void PublishSnapshot()
    {
        PlayerOrb? player = _world.Player;
        double playerRadius = player?.Radius ?? 0.0;
        double progress = Config.VictoryRadius <= 0.0
            ? 0.0
            : System.Math.Clamp(playerRadius / Config.VictoryRadius, 0.0, 1.0);

        _camera.UpdateFocus(player?.IsDestroyed == false ? player.Position : null);

        _eventBus.Publish(new HudUpdatedEvent(
            playerRadius,
            Config.VictoryRadius,
            progress,
            _camera.Zoom,
            _currentState.Name));

        _eventBus.Publish(new GameSnapshot(
            _world.Orbs.ToList(),
            player,
            _world.Sun,
            _currentState.Name,
            _camera.Zoom,
            CameraCenter: _camera.Center));
    }

    /// <summary>
    /// Test helper: force player radius for victory/defeat state coverage without long simulations.
    /// </summary>
    public void DebugSetPlayerRadius(double radius)
    {
        _world.Player?.SetRadius(radius);
    }

    /// <summary>
    /// Test helper: destroy the player immediately.
    /// </summary>
    public void DebugDestroyPlayer()
    {
        _world.Player?.MarkDestroyed();
    }
}
