using Osmos.Core.Math;

namespace Osmos.Core.Models;

/// <summary>
/// Static central orange Sun orb generating unidirectional gravity and remaining immovable on absorption.
/// </summary>
public sealed class SunOrb : OrbBase
{
    public SunOrb(int id, Vector2D position, double radius)
        : base(id, position, Vector2D.Zero, radius)
    {
    }

    public override OrbKind Kind => OrbKind.Sun;

    protected override bool CanChangeVelocity => false;

    public override OrbThreatLevel GetThreatRelativeTo(PlayerOrb? player) => OrbThreatLevel.Sun;
}
