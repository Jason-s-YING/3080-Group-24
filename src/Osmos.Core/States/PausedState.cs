using Osmos.Core.Engine;

namespace Osmos.Core.States;

public sealed class PausedState : IGameState
{
    public static PausedState Instance { get; } = new();

    private PausedState()
    {
    }

    public string Name => "Paused";

    public void Enter(GameEngine engine)
    {
    }

    public void Exit(GameEngine engine)
    {
    }

    public void Update(GameEngine engine, double frameDeltaSeconds)
    {
        // Physics frozen while paused; still drain zoom/UI commands.
        engine.DrainNonGameplayCommands();
        engine.PublishSnapshot();
    }

    public void Start(GameEngine engine) => engine.TransitionTo(PlayingState.Instance);

    public void TogglePause(GameEngine engine) => engine.TransitionTo(PlayingState.Instance);

    public void Restart(GameEngine engine)
    {
        engine.RebuildStage();
        engine.TransitionTo(PlayingState.Instance);
    }
}
