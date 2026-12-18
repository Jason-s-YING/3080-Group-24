using Osmos.Core.Engine;

namespace Osmos.Core.States;

public sealed class MenuState : IGameState
{
    public static MenuState Instance { get; } = new();

    private MenuState()
    {
    }

    public string Name => "Menu";

    public void Enter(GameEngine engine)
    {
    }

    public void Exit(GameEngine engine)
    {
    }

    public void Update(GameEngine engine, double frameDeltaSeconds)
    {
        // Menu drains Start/Restart/Zoom so UI can leave Menu without a physics tick.
        engine.DrainNonGameplayCommands();
        engine.PublishSnapshot();
    }

    public void Start(GameEngine engine)
    {
        // Rebuild so Start F1O / Start Random always materialize the selected mode.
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
