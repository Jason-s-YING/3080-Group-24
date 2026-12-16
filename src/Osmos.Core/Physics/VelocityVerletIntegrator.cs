using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// 2nd-order symplectic Velocity Verlet integrator (primary production strategy).
/// </summary>
public sealed class VelocityVerletIntegrator : IPhysicsIntegrator
{
    public void Step(IReadOnlyList<OrbBase> orbs, UniverseConfig config, double dt)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        ArgumentNullException.ThrowIfNull(config);

        double dt2 = dt * dt;
        for (int i = 0; i < orbs.Count; i++)
        {
            OrbBase orb = orbs[i];
            if (orb.IsDestroyed || orb.Kind == OrbKind.Sun)
            {
                continue;
            }

            Vector2D position = orb.Position;
            Vector2D velocity = orb.Velocity;
            Vector2D acceleration = SolarGravity.AccelerationAt(
                position,
                config.SolarMu,
                config.GravitySofteningRadius);

            Vector2D newPosition = position + velocity * dt + acceleration * (0.5 * dt2);
            Vector2D newAcceleration = SolarGravity.AccelerationAt(
                newPosition,
                config.SolarMu,
                config.GravitySofteningRadius);
            Vector2D newVelocity = velocity + (acceleration + newAcceleration) * (0.5 * dt);

            orb.AdvanceKinematics(newPosition, newVelocity);
        }
    }
}
