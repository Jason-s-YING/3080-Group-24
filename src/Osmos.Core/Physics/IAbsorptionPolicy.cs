using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// Continuous collision absorption with exact area conservation and momentum transfer.
/// </summary>
public interface IAbsorptionPolicy
{
    void Resolve(IReadOnlyList<OrbBase> orbs, UniverseConfig config);
}
