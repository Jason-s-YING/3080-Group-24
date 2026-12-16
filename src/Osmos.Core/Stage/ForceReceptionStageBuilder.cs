using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Patterns;
using Osmos.Core.Physics;

namespace Osmos.Core.Stage;

/// <summary>
/// Deterministic F1O stage builder: static sun, player on R=420, 38 non-overlapping enemies (Seed=3080).
/// </summary>
public sealed class ForceReceptionStageBuilder
{
    private static readonly double[] RingRadii = [200.0, 290.0, 360.0, 420.0, 540.0, 680.0, 820.0];

    // Counts of enemies per ring (player occupies θ=0 on the R=420 ring). Total = 38.
    private static readonly int[] EnemiesPerRing = [5, 5, 6, 5, 6, 6, 5];

    private readonly IOrbFactory _orbFactory;
    private readonly UniverseConfig _config;

    public ForceReceptionStageBuilder(IOrbFactory orbFactory, UniverseConfig? config = null)
    {
        _orbFactory = orbFactory ?? throw new ArgumentNullException(nameof(orbFactory));
        _config = config ?? UniverseConfig.Default;
    }

    public GameWorld Build()
    {
        _orbFactory.ResetIds();
        var world = new GameWorld(_config);

        SunOrb sun = _orbFactory.CreateSun(Vector2D.Zero, _config.SunRadius);
        world.AddOrb(sun);

        Vector2D playerPosition = new(_config.PlayerStartOrbitRadius, 0.0);
        Vector2D playerVelocity = SolarGravity.CircularOrbitVelocity(playerPosition, _config.SolarMu);
        PlayerOrb player = _orbFactory.CreatePlayer(
            playerPosition,
            playerVelocity,
            _config.PlayerStartRadius);
        world.AddOrb(player);

        var rng = new Random(_config.StageSeed);
        var placements = new List<(Vector2D Position, double Radius)>();
        placements.Add((playerPosition, _config.PlayerStartRadius));
        placements.Add((Vector2D.Zero, _config.SunRadius));

        for (int ringIndex = 0; ringIndex < RingRadii.Length; ringIndex++)
        {
            double ringRadius = RingRadii[ringIndex];
            int enemyCount = EnemiesPerRing[ringIndex];
            double baseAngle = ringIndex == 3 ? System.Math.PI / enemyCount : rng.NextDouble() * System.Math.Tau;
            bool isInner = ringIndex <= 2;
            bool isOuter = ringIndex >= 4;

            int hazardsOnRing = isInner && ringIndex == 1 ? 2 : isInner && ringIndex == 2 ? 1 : 0;

            for (int i = 0; i < enemyCount; i++)
            {
                double angle = baseAngle + i * (System.Math.Tau / enemyCount);
                // Nudge angles on the player ring so nothing lands on θ=0.
                if (ringIndex == 3)
                {
                    angle = (i + 0.5) * (System.Math.Tau / enemyCount);
                }

                double radius = SampleEnemyRadius(rng, isInner, isOuter, hazardsOnRing > 0 && i < hazardsOnRing);
                Vector2D position = new(
                    ringRadius * System.Math.Cos(angle),
                    ringRadius * System.Math.Sin(angle));

                if (!TryPlaceWithoutOverlap(placements, position, radius, out Vector2D resolvedPosition, out double resolvedRadius))
                {
                    // Fall back to a slightly smaller orb if packing is tight.
                    resolvedRadius = System.Math.Min(resolvedRadius, 12.0);
                    if (!TryPlaceWithoutOverlap(placements, position, resolvedRadius, out resolvedPosition, out resolvedRadius))
                    {
                        continue;
                    }
                }

                Vector2D velocity = SolarGravity.CircularOrbitVelocity(resolvedPosition, _config.SolarMu);
                EnemyOrb enemy = _orbFactory.CreateEnemy(resolvedPosition, velocity, resolvedRadius);
                world.AddOrb(enemy);
                placements.Add((resolvedPosition, resolvedRadius));
            }
        }

        EnsureEnemyCount(world, placements, rng);
        return world;
    }

    private void EnsureEnemyCount(
        GameWorld world,
        List<(Vector2D Position, double Radius)> placements,
        Random rng)
    {
        int enemyCount = world.Orbs.Count(o => o.Kind == OrbKind.Enemy);
        int guard = 0;
        while (enemyCount < 38 && guard < 200)
        {
            guard++;
            double ringRadius = RingRadii[rng.Next(RingRadii.Length)];
            double angle = rng.NextDouble() * System.Math.Tau;
            double radius = 10.0 + rng.NextDouble() * 8.0;
            Vector2D position = new(ringRadius * System.Math.Cos(angle), ringRadius * System.Math.Sin(angle));

            if (!TryPlaceWithoutOverlap(placements, position, radius, out Vector2D resolvedPosition, out double resolvedRadius))
            {
                continue;
            }

            // Keep clear of the exact player spawn slot.
            if ((resolvedPosition - new Vector2D(_config.PlayerStartOrbitRadius, 0.0)).Length < 40.0)
            {
                continue;
            }

            Vector2D velocity = SolarGravity.CircularOrbitVelocity(resolvedPosition, _config.SolarMu);
            world.AddOrb(_orbFactory.CreateEnemy(resolvedPosition, velocity, resolvedRadius));
            placements.Add((resolvedPosition, resolvedRadius));
            enemyCount++;
        }

        if (enemyCount != 38)
        {
            throw new InvalidOperationException(
                $"F1O stage expected 38 enemies but built {enemyCount}. Adjust packing parameters.");
        }
    }

    private static double SampleEnemyRadius(Random rng, bool isInner, bool isOuter, bool forceHazard)
    {
        if (forceHazard)
        {
            return 25.0 + rng.NextDouble() * 7.0; // [25, 32]
        }

        if (isInner)
        {
            return 9.0 + rng.NextDouble() * 10.0; // [9, 19]
        }

        if (isOuter)
        {
            return 14.0 + rng.NextDouble() * 28.0; // [14, 42]
        }

        // Player ring companions.
        return 12.0 + rng.NextDouble() * 16.0; // [12, 28]
    }

    private static bool TryPlaceWithoutOverlap(
        List<(Vector2D Position, double Radius)> placements,
        Vector2D candidate,
        double radius,
        out Vector2D resolvedPosition,
        out double resolvedRadius)
    {
        resolvedPosition = candidate;
        resolvedRadius = radius;
        const double margin = 2.0;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            bool overlaps = false;
            for (int i = 0; i < placements.Count; i++)
            {
                (Vector2D otherPos, double otherRadius) = placements[i];
                double minSeparation = resolvedRadius + otherRadius + margin;
                if ((resolvedPosition - otherPos).Length < minSeparation)
                {
                    overlaps = true;
                    resolvedRadius = System.Math.Max(8.0, resolvedRadius * 0.85);
                    break;
                }
            }

            if (!overlaps)
            {
                return true;
            }
        }

        return false;
    }
}
