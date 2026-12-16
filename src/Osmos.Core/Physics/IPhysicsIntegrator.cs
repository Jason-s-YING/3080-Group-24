using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// Strategy for advancing non-sun orb kinematics under unidirectional solar gravity.
/// </summary>
public interface IPhysicsIntegrator
{
    void Step(IReadOnlyList<OrbBase> orbs, UniverseConfig config, double dt);
}
