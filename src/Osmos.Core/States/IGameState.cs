using Osmos.Core.Engine;

namespace Osmos.Core.States;

/// <summary>
/// GoF State interface for the Osmos lifecycle (Singleton concrete states).
/// </summary>
public interface IGameState
{
    string Name { get; }

    void Enter(GameEngine engine);

    void Exit(GameEngine engine);

    void Update(GameEngine engine, double frameDeltaSeconds);

    void Start(GameEngine engine);

    void TogglePause(GameEngine engine);

    void Restart(GameEngine engine);

    void ReturnToMenu(GameEngine engine)
    {
        engine.ResetAccumulator();
        engine.TransitionTo(MenuState.Instance);
    }
}
