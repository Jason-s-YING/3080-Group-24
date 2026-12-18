using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// Classic Explicit Euler baseline used to demonstrate orbital drift versus Verlet.
/// </summary>
public sealed class ExplicitEulerIntegrator : IPhysicsIntegrator
{
    public void Step(IReadOnlyList<OrbBase> orbs, UniverseConfig config, double dt)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        ArgumentNullException.ThrowIfNull(config);

        for (int i = 0; i < orbs.Count; i++)
        {
            OrbBase orb = orbs[i];
            if (orb.IsDestroyed || orb.Kind == OrbKind.Sun)
            {
                continue;
            }

            Vector2D acceleration = SolarGravity.AccelerationAt(
                orb.Position,
                config.SolarMu,
                config.GravitySofteningRadius);

            Vector2D newPosition = orb.Position + orb.Velocity * dt;
            Vector2D newVelocity = orb.Velocity + acceleration * dt;
            orb.AdvanceKinematics(newPosition, newVelocity);
        }
    }
}
