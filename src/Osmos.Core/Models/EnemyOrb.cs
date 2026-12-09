using Osmos.Core.Math;

namespace Osmos.Core.Models;

/// <summary>
/// AI/orbital enemy orb colored Purple when strictly smaller than player and Red otherwise.
/// </summary>
public sealed class EnemyOrb : OrbBase
{
    public EnemyOrb(int id, Vector2D position, Vector2D velocity, double radius)
        : base(id, position, velocity, radius)
    {
    }

    public override OrbKind Kind => OrbKind.Enemy;

    public override OrbThreatLevel GetThreatRelativeTo(PlayerOrb? player)
    {
        if (player is null || player.IsDestroyed)
        {
            return OrbThreatLevel.LargerHazard;
        }

        return Mass < player.Mass ? OrbThreatLevel.SmallerPrey : OrbThreatLevel.LargerHazard;
    }
}
