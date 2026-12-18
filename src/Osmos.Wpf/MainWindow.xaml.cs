using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Osmos.Core.Commands;
using Osmos.Core.Engine;
using Osmos.Core.Events;
using Osmos.Core.Math;
using Osmos.Wpf.Rendering;
using Osmos.Wpf.ViewModels;

namespace Osmos.Wpf;

/// <summary>
/// lecA_pattern View + Controller: CompositionTarget loop (~60 FPS), Command enqueue.
/// lec5 MVVM: DataContext = <see cref="GameViewModel"/> for HUD texts / chrome ICommands.
/// Hold-to-eject lives in this input layer (see <see cref="GameViewModel.EjectCooldownSeconds"/>).
/// </summary>
public partial class MainWindow : Window
{
    private readonly GameViewModel _vm;
    private readonly OrbVisualPool _visualPool;
    private readonly PropulsionFx _propulsionFx;
    private readonly AbsorbGlitterFx _absorbGlitterFx;
    private readonly CameraPunch _cameraPunch;
    private readonly Stopwatch _clock = new();
    private GameSnapshot? _latestSnapshot;
    private bool _renderingHooked;

    private bool _holdingEject;
    private double _ejectCooldownRemaining;

    public MainWindow()
    {
        InitializeComponent();

        var engine = new GameEngine();
        _vm = new GameViewModel(engine);
        DataContext = _vm;

        _visualPool = new OrbVisualPool(GameCanvas, OrbBrushFlyweight.Instance);
        _propulsionFx = new PropulsionFx(GameCanvas);
        _absorbGlitterFx = new AbsorbGlitterFx(GameCanvas, OrbBrushFlyweight.Instance);
        _cameraPunch = new CameraPunch(GameCanvas);

        engine.EventBus.Subscribe<GameSnapshot>(OnSnapshot);

        Loaded += (_, _) =>
        {
            SyncViewport();
            engine.PublishSnapshot();
            StartRenderLoop();
        };

        Closed += (_, _) => StopRenderLoop();
    }

    private GameEngine Engine => _vm.Engine;

    private void StartRenderLoop()
    {
        if (_renderingHooked)
        {
            return;
        }

        _clock.Restart();
        CompositionTarget.Rendering += OnRendering;
        _renderingHooked = true;
    }

    private void StopRenderLoop()
    {
        if (!_renderingHooked)
        {
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _renderingHooked = false;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        double rawDt = _clock.Elapsed.TotalSeconds;
        _clock.Restart();

        // PHYSICS_AND_GAMEPLAY_SPEC §4.2: clamp frame Δt to 0.05s (engine also clamps).
        double dt = System.Math.Min(rawDt, 0.05);
        Engine.Update(dt);

        TickHoldEject(dt);

        if (_latestSnapshot is not null)
        {
            _absorbGlitterFx.Observe(_latestSnapshot, Engine.Camera);
            _visualPool.Render(_latestSnapshot, Engine.Camera);
        }

        _propulsionFx.Update(dt, Engine.Camera);
        _absorbGlitterFx.Update(dt);
        _cameraPunch.Update(dt);
        _vm.TickZoomHint(dt);
    }

    /// <summary>
    /// While LMB held: pulse continuous eject on cooldown (not charge-and-release).
    /// Cooldown constant: <see cref="GameViewModel.EjectCooldownSeconds"/> (0.12s).
    /// </summary>
    private void TickHoldEject(double dt)
    {
        if (_vm.StateName != "Playing")
        {
            if (_holdingEject)
            {
                EndHoldEject();
            }

            return;
        }

        if (!_holdingEject)
        {
            return;
        }

        _ejectCooldownRemaining -= dt;
        if (_ejectCooldownRemaining > 0.0)
        {
            return;
        }

        TryPulseEject();
        _ejectCooldownRemaining = GameViewModel.EjectCooldownSeconds;
    }

    private void TryPulseEject()
    {
        Point p = Mouse.GetPosition(GameCanvas);
        Vector2D world = Engine.Camera.ScreenToWorld(new Vector2D(p.X, p.Y));

        if (_latestSnapshot?.Player is { IsDestroyed: false } player)
        {
            _propulsionFx.Burst(player.Position, world, Engine.Camera);
            _cameraPunch.Kick(player.Position, world);
        }

        Engine.EnqueueCommand(new EjectPropulsionCommand(world));
    }

    private void OnSnapshot(GameSnapshot snapshot) => _latestSnapshot = snapshot;

    private void SyncViewport()
    {
        double w = GameCanvas.ActualWidth > 1 ? GameCanvas.ActualWidth : ActualWidth;
        double h = GameCanvas.ActualHeight > 1 ? GameCanvas.ActualHeight : ActualHeight;
        Engine.SetViewport(w, h);
    }

    private void GameCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => SyncViewport();

    private void GameCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_vm.StateName != "Playing")
        {
            return;
        }

        _holdingEject = true;
        _ejectCooldownRemaining = 0.0;
        GameCanvas.CaptureMouse();
        TryPulseEject();
        _ejectCooldownRemaining = GameViewModel.EjectCooldownSeconds;
        e.Handled = true;
    }

    private void GameCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        EndHoldEject();
        e.Handled = true;
    }

    private void GameCanvas_LostMouseCapture(object sender, MouseEventArgs e) => EndHoldEject();

    private void EndHoldEject()
    {
        _holdingEject = false;
        if (GameCanvas.IsMouseCaptured)
        {
            GameCanvas.ReleaseMouseCapture();
        }
    }

    private void GameCanvas_MouseWheel(object sender, MouseWheelEventArgs e) =>
        ApplyWheel(e);

    private void Window_MouseWheel(object sender, MouseWheelEventArgs e) =>
        ApplyWheel(e);

    private void ApplyWheel(MouseWheelEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        int notches = e.Delta > 0 ? 1 : -1;
        Engine.EnqueueCommand(new AdjustZoomCommand(notches));
        e.Handled = true;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Space:
            case Key.Escape:
                if (_vm.StateName is "Playing" or "Paused")
                {
                    Engine.EnqueueCommand(new TogglePauseCommand());
                    e.Handled = true;
                }
                break;

            case Key.R:
                Engine.EnqueueCommand(new RestartGameCommand());
                e.Handled = true;
                break;

            case Key.M:
                if (_vm.ReturnToMenuCommand.CanExecute(null))
                {
                    EndHoldEject();
                    _vm.ReturnToMenuCommand.Execute(null);
                    e.Handled = true;
                }
                break;

            case Key.Enter:
                if (_vm.StartCommand.CanExecute(null))
                {
                    _vm.StartCommand.Execute(null);
                    e.Handled = true;
                }
                break;
        }
    }
}
