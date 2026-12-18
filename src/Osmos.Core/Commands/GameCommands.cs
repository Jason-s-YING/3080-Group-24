using Osmos.Core.Math;
using Osmos.Core.Stage;

namespace Osmos.Core.Commands;

/// <summary>
/// GoF Command (lecA_pattern / MVC controller actions): queued input requests
/// drained by <c>GameEngine</c> — keeps WPF free of physics side-effects.
/// </summary>
public interface IGameCommand
{
    string Name { get; }
}

/// <summary>Left-click propulsion toward a world-space aim point (US-04).</summary>
public sealed record EjectPropulsionCommand(Vector2D WorldTarget) : IGameCommand
{
    public string Name => nameof(EjectPropulsionCommand);
}

/// <summary>Mouse-wheel zoom notches; positive = zoom in (US-07).</summary>
public sealed record AdjustZoomCommand(int WheelNotches) : IGameCommand
{
    public string Name => nameof(AdjustZoomCommand);
}

/// <summary>
/// Leave Menu / resume from Victory-Defeat into Playing (US-10).
/// Default <see cref="StageMode.F1O"/> keeps existing tests and Enter-key path.
/// </summary>
public sealed record StartGameCommand(StageMode Mode = StageMode.F1O) : IGameCommand
{
    public string Name => nameof(StartGameCommand);
}

/// <summary>Toggle Playing ↔ Paused via Space/Esc (US-10).</summary>
public sealed record TogglePauseCommand : IGameCommand
{
    public string Name => nameof(TogglePauseCommand);
}

/// <summary>
/// Rebuild active stage and return to Playing (US-10, key R).
/// F1O keeps Seed=3080; Random rolls a new seed.
/// </summary>
public sealed record RestartGameCommand : IGameCommand
{
    public string Name => nameof(RestartGameCommand);
}
