using Osmos.Core.Math;

namespace Osmos.Core.Commands;

public interface IGameCommand
{
}

public sealed record EjectPropulsionCommand(Vector2D WorldTarget) : IGameCommand;

public sealed record AdjustZoomCommand(int WheelNotches) : IGameCommand;

public sealed record StartGameCommand : IGameCommand;

public sealed record TogglePauseCommand : IGameCommand;

public sealed record RestartGameCommand : IGameCommand;
