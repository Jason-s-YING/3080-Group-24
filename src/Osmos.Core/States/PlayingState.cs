using Osmos.Core.Engine;

namespace Osmos.Core.States;

public sealed class PlayingState : IGameState
{
    public static PlayingState Instance { get; } = new();

    private PlayingState()
    {
    }

    public string Name => "Playing";

    public void Enter(GameEngine engine)
    {
        engine.ResetAccumulator();
    }

    public void Exit(GameEngine engine)
    {
    }

    public void Update(GameEngine engine, double frameDeltaSeconds) =>
        engine.AdvancePlaying(frameDeltaSeconds);

    public void Start(GameEngine engine)
    {
    }

    public void TogglePause(GameEngine engine) => engine.TransitionTo(PausedState.Instance);

    public void Restart(GameEngine engine)
    {
        engine.RebuildStage();
        engine.TransitionTo(PlayingState.Instance);
    }
}
