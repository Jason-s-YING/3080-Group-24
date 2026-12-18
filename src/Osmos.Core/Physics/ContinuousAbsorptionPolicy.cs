using Osmos.Core.Models;

namespace Osmos.Core.Physics;

/// <summary>
/// Pairwise continuous absorption: tangent overlap geometry, complete absorption threshold,
/// sun-static invariance, and linear-momentum conservation for non-sun absorbers.
/// </summary>
public sealed class ContinuousAbsorptionPolicy : IAbsorptionPolicy
{
    public void Resolve(IReadOnlyList<OrbBase> orbs, UniverseConfig config)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        ArgumentNullException.ThrowIfNull(config);

        for (int i = 0; i < orbs.Count; i++)
        {
            OrbBase a = orbs[i];
            if (a.IsDestroyed)
            {
                continue;
            }

            for (int j = i + 1; j < orbs.Count; j++)
            {
                OrbBase b = orbs[j];
                if (b.IsDestroyed || a.IsDestroyed)
                {
                    continue;
                }

                ResolvePair(a, b, config.MinAliveRadius);
            }
        }
    }

    private static void ResolvePair(OrbBase first, OrbBase second, double minAliveRadius)
    {
        double distance = (first.Position - second.Position).Length;
        double combinedRadii = first.Radius + second.Radius;
        if (distance >= combinedRadii)
        {
            return;
        }

        SelectAbsorberAndPrey(first, second, out OrbBase absorber, out OrbBase prey);

        double totalAreaOverPi = absorber.Radius * absorber.Radius + prey.Radius * prey.Radius;
        double completeThreshold = System.Math.Sqrt(totalAreaOverPi);

        if (distance <= completeThreshold)
        {
            AbsorbCompletely(absorber, prey);
            return;
        }

        double discriminant = 2.0 * totalAreaOverPi - distance * distance;
        if (discriminant < 0.0)
        {
            AbsorbCompletely(absorber, prey);
            return;
        }

        double root = System.Math.Sqrt(discriminant);
        double newAbsorberRadius = (distance + root) * 0.5;
        double newPreyRadius = (distance - root) * 0.5;

        if (newPreyRadius <= minAliveRadius)
        {
            AbsorbCompletely(absorber, prey);
            return;
        }

        double deltaMass = System.Math.PI * (prey.Radius * prey.Radius - newPreyRadius * newPreyRadius);
        if (deltaMass <= 0.0)
        {
            return;
        }

        absorber.ApplyAbsorption(deltaMass, prey.Velocity);
        prey.ShrinkBy(deltaMass);

        if (prey.Radius <= minAliveRadius || prey.IsDestroyed)
        {
            if (!prey.IsDestroyed)
            {
                AbsorbCompletely(absorber, prey);
            }
        }
        else
        {
            // Keep geometric tangent condition exact after mass transfer rounding.
            absorber.SetRadius(newAbsorberRadius);
            prey.SetRadius(newPreyRadius);
        }
    }

    private static void SelectAbsorberAndPrey(OrbBase first, OrbBase second, out OrbBase absorber, out OrbBase prey)
    {
        if (first.Kind == OrbKind.Sun)
        {
            absorber = first;
            prey = second;
            return;
        }

        if (second.Kind == OrbKind.Sun)
        {
            absorber = second;
            prey = first;
            return;
        }

        if (first.Mass > second.Mass)
        {
            absorber = first;
            prey = second;
            return;
        }

        if (second.Mass > first.Mass)
        {
            absorber = second;
            prey = first;
            return;
        }

        // Equal mass: deterministic tie-break by smaller Id.
        if (first.Id < second.Id)
        {
            absorber = first;
            prey = second;
        }
        else
        {
            absorber = second;
            prey = first;
        }
    }

    private static void AbsorbCompletely(OrbBase absorber, OrbBase prey)
    {
        if (prey.IsDestroyed || prey.Mass <= 0.0)
        {
            prey.MarkDestroyed();
            return;
        }

        double deltaMass = prey.Mass;
        absorber.ApplyAbsorption(deltaMass, prey.Velocity);
        prey.MarkDestroyed();
    }
}
