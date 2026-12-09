using Osmos.Core.Math;
using Osmos.Core.Patterns;

namespace Osmos.Core.Models;

/// <summary>
/// Player-controlled blue orb capable of momentum-conserving split propulsion.
/// </summary>
public sealed class PlayerOrb : OrbBase
{
    public PlayerOrb(int id, Vector2D position, Vector2D velocity, double radius)
        : base(id, position, velocity, radius)
    {
    }

    public override OrbKind Kind => OrbKind.Player;

    public bool CanEject(double minEjectableRadius) =>
        !IsDestroyed && Radius > minEjectableRadius;

    /// <summary>
    /// Splits a fraction alpha of player mass, applies opposite recoil, and spawns an EnemyOrb clear of self-absorption.
    /// </summary>
    public EnemyOrb? TrySplitAndEject(Vector2D worldTarget, UniverseConfig config, IOrbFactory orbFactory)
    {
        if (!CanEject(config.MinEjectableRadius))
        {
            return null;
        }

        Vector2D aim = worldTarget - Position;
        double aimDistance = aim.Length;
        if (aimDistance < config.MinAimDistance)
        {
            return null;
        }

        Vector2D unitAim = aim / aimDistance;
        double alpha = config.EjectionMassFraction;
        double ejectedMass = alpha * Mass;
        double remainingMass = (1.0 - alpha) * Mass;

        double newPlayerRadius = System.Math.Sqrt(remainingMass / System.Math.PI);
        double ejectedRadius = System.Math.Sqrt(ejectedMass / System.Math.PI);

        Vector2D originalVelocity = Velocity;
        Vector2D newPlayerVelocity = originalVelocity - unitAim * (alpha * config.EjectionRelativeSpeed);
        Vector2D ejectedVelocity = originalVelocity + unitAim * ((1.0 - alpha) * config.EjectionRelativeSpeed);
        Vector2D ejectedPosition = Position + unitAim * (newPlayerRadius + ejectedRadius + config.EjectionSpawnGap);

        Mass = remainingMass;
        Velocity = newPlayerVelocity;

        return orbFactory.CreateEnemy(ejectedPosition, ejectedVelocity, ejectedRadius);
    }

    public override OrbThreatLevel GetThreatRelativeTo(PlayerOrb? player) => OrbThreatLevel.Self;
}
