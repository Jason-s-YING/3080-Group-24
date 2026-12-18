namespace Osmos.Core.Commands;

/// <summary>
/// Return to Menu overlay from Playing/Paused/Victory/Defeat so the player can switch stage modes.
/// </summary>
public sealed record ReturnToMenuCommand : IGameCommand
{
    public string Name => nameof(ReturnToMenuCommand);
}
