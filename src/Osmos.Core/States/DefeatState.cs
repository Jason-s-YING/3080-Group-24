using Osmos.Core.Engine;

namespace Osmos.Core.States;

public sealed class DefeatState : IGameState
{
    public static DefeatState Instance { get; } = new();

    private DefeatState()
    {
    }

    public string Name => "Defeat";

    public void Enter(GameEngine engine)
    {
    }

    public void Exit(GameEngine engine)
    {
    }

    public void Update(GameEngine engine, double frameDeltaSeconds)
    {
        engine.DrainNonGameplayCommands();
        engine.PublishSnapshot();
    }

    public void Start(GameEngine engine)
    {
        engine.RebuildStage();
        engine.TransitionTo(PlayingState.Instance);
    }

    public void TogglePause(GameEngine engine)
    {
    }

    public void Restart(GameEngine engine)
    {
        engine.RebuildStage();
        engine.TransitionTo(PlayingState.Instance);
    }
}
