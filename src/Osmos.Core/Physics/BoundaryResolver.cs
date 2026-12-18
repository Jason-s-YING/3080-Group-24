using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// Continuous erosion against the circular universe boundary (R_univ).
/// </summary>
public sealed class BoundaryResolver
{
    public void Resolve(IReadOnlyList<OrbBase> orbs, UniverseConfig config)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        ArgumentNullException.ThrowIfNull(config);

        double universeRadius = config.UniverseRadius;
        double minAliveRadius = config.MinAliveRadius;

        for (int i = 0; i < orbs.Count; i++)
        {
            OrbBase orb = orbs[i];
            if (orb.IsDestroyed || orb.Kind == OrbKind.Sun)
            {
                continue;
            }

            double distance = orb.Position.Length;
            if (distance + orb.Radius <= universeRadius)
            {
                continue;
            }

            if (distance >= universeRadius)
            {
                orb.MarkDestroyed();
                continue;
            }

            double erodedRadius = System.Math.Max(0.0, universeRadius - distance);
            if (erodedRadius <= minAliveRadius)
            {
                orb.MarkDestroyed();
                continue;
            }

            orb.SetRadius(erodedRadius);
        }
    }
}
