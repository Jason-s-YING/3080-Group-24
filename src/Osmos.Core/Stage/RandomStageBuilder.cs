using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Patterns;
using Osmos.Core.Physics;

namespace Osmos.Core.Stage;

/// <summary>
/// Procedural Big/Random stage: player on a safe orbit annulus, 150–180 non-overlapping
/// enemies with radial size bias (small near sun, large outer), circular-orbit velocities,
/// soft winnability mass budget (1.6× m_win from <see cref="UniverseConfig.VictoryRadius"/>).
/// Intended for <see cref="UniverseConfig.Big"/> (R=4000); orb radii stay course-scale.
/// </summary>
public sealed class RandomStageBuilder
{
    public const int MinEnemyCount = 150;
    public const int MaxEnemyCount = 180;
    public const double MinEnemyRadius = 9.0;
    public const double MaxEnemyRadius = 42.0;
    public const double MassBudgetFactor = 1.6;
    public const int MaxLayoutAttempts = 48;
    private const double PackMargin = 2.0;

    private readonly IOrbFactory _orbFactory;
    private readonly UniverseConfig _config;

    public RandomStageBuilder(IOrbFactory orbFactory, UniverseConfig? config = null)
    {
        _orbFactory = orbFactory ?? throw new ArgumentNullException(nameof(orbFactory));
        _config = config ?? UniverseConfig.Big;
    }

    public GameWorld Build()
    {
        double winMass = System.Math.PI * _config.VictoryRadius * _config.VictoryRadius;
        double minNonSunMass = MassBudgetFactor * winMass;

        for (int attempt = 0; attempt < MaxLayoutAttempts; attempt++)
        {
            var rng = new Random(HashSeed(_config.StageSeed, attempt));
            GameWorld world = BuildOnce(rng, forceWinnableBias: attempt >= MaxLayoutAttempts - 4);
            double nonSunMass = world.Orbs.Where(o => o.Kind != OrbKind.Sun).Sum(o => o.Mass);
            if (nonSunMass >= minNonSunMass - 1e-6)
            {
                return world;
            }
        }

        // Guaranteed last resort: mid count + larger prey until mass budget holds.
        GameWorld? best = null;
        double bestMass = -1.0;
        for (int extra = 0; extra < 24; extra++)
        {
            var fallbackRng = new Random(HashSeed(_config.StageSeed, MaxLayoutAttempts + extra));
            GameWorld world = BuildOnce(fallbackRng, forceWinnableBias: true);
            double nonSunMass = world.Orbs.Where(o => o.Kind != OrbKind.Sun).Sum(o => o.Mass);
            if (nonSunMass >= minNonSunMass - 1e-6)
            {
                return world;
            }

            if (nonSunMass > bestMass)
            {
                bestMass = nonSunMass;
                best = world;
            }
        }

        return best ?? BuildOnce(new Random(HashSeed(_config.StageSeed, -1)), forceWinnableBias: true);
    }

    private GameWorld BuildOnce(Random rng, bool forceWinnableBias)
    {
        _orbFactory.ResetIds();
        var world = new GameWorld(_config);

        SunOrb sun = _orbFactory.CreateSun(Vector2D.Zero, _config.SunRadius);
        world.AddOrb(sun);

        Vector2D playerPosition = SamplePlayerPosition(rng);
        Vector2D playerVelocity = SolarGravity.CircularOrbitVelocity(playerPosition, _config.SolarMu);
        PlayerOrb player = _orbFactory.CreatePlayer(
            playerPosition,
            playerVelocity,
            _config.PlayerStartRadius);
        world.AddOrb(player);

        var placements = new List<(Vector2D Position, double Radius)>
        {
            (Vector2D.Zero, _config.SunRadius),
            (playerPosition, _config.PlayerStartRadius)
        };

        // Forced layouts use a mid count so large-radius packing still fills.
        int enemyCount = forceWinnableBias
            ? rng.Next(160, 171)
            : rng.Next(MinEnemyCount, MaxEnemyCount + 1);
        int placed = 0;
        int guard = 0;
        int guardLimit = enemyCount * 160;

        while (placed < enemyCount && guard < guardLimit)
        {
            guard++;
            if (!TrySampleEnemyPlacement(rng, forceWinnableBias, out Vector2D position, out double radius))
            {
                continue;
            }

            if (!TryPlaceWithoutOverlap(placements, position, radius, out Vector2D resolved, out double resolvedRadius))
            {
                continue;
            }

            Vector2D velocity = SolarGravity.CircularOrbitVelocity(resolved, _config.SolarMu);
            world.AddOrb(_orbFactory.CreateEnemy(resolved, velocity, resolvedRadius));
            placements.Add((resolved, resolvedRadius));
            placed++;
        }

        if (placed < MinEnemyCount)
        {
            // Empty / under-filled layouts fail the mass check and trigger a retry.
            return world;
        }

        return world;
    }

    private Vector2D SamplePlayerPosition(Random rng)
    {
        double orbitMin = _config.PlayerOrbitMin;
        double orbitMax = _config.PlayerOrbitMax;
        for (int i = 0; i < 64; i++)
        {
            double orbitR = orbitMin + rng.NextDouble() * (orbitMax - orbitMin);
            double angle = rng.NextDouble() * System.Math.Tau;
            Vector2D position = new(orbitR * System.Math.Cos(angle), orbitR * System.Math.Sin(angle));
            if (IsClearOfSunAndBoundary(position, _config.PlayerStartRadius))
            {
                return position;
            }
        }

        // Deterministic safe fallback on the configured player start ring.
        return new Vector2D(_config.PlayerStartOrbitRadius, 0.0);
    }

    /// <summary>
    /// Samples orbit first, then radius from radial size bias (small inner → large outer).
    /// </summary>
    private bool TrySampleEnemyPlacement(
        Random rng,
        bool forceWinnableBias,
        out Vector2D position,
        out double radius)
    {
        double minOrbit = _config.SunRadius + MinEnemyRadius + PackMargin + 8.0;
        double maxOrbit = _config.UniverseRadius - MaxEnemyRadius - PackMargin - 8.0;
        if (maxOrbit <= minOrbit)
        {
            position = Vector2D.Zero;
            radius = MinEnemyRadius;
            return false;
        }

        double orbitR = minOrbit + rng.NextDouble() * (maxOrbit - minOrbit);
        double t = (orbitR - minOrbit) / (maxOrbit - minOrbit);

        // Radial size bias: small enemies near sun, large enemies outer.
        double baseRadius = MinEnemyRadius + t * (MaxEnemyRadius - MinEnemyRadius);
        double jitter = (rng.NextDouble() - 0.5) * 8.0;
        radius = System.Math.Clamp(baseRadius + jitter, MinEnemyRadius, MaxEnemyRadius);

        if (forceWinnableBias)
        {
            // Lift floor toward mid/large while keeping outer bias for soft winnability.
            double lifted = System.Math.Max(radius, 22.0 + t * (MaxEnemyRadius - 22.0));
            radius = System.Math.Clamp(lifted, MinEnemyRadius, MaxEnemyRadius);
        }

        // Ensure chosen radius still fits at this orbit.
        if (orbitR < _config.SunRadius + radius + PackMargin + 8.0 ||
            orbitR > _config.UniverseRadius - radius - PackMargin - 8.0)
        {
            position = Vector2D.Zero;
            return false;
        }

        double angle = rng.NextDouble() * System.Math.Tau;
        position = new Vector2D(orbitR * System.Math.Cos(angle), orbitR * System.Math.Sin(angle));
        return IsClearOfSunAndBoundary(position, radius);
    }

    private bool IsClearOfSunAndBoundary(Vector2D position, double radius)
    {
        double dist = position.Length;
        if (dist < _config.SunRadius + radius + PackMargin)
        {
            return false;
        }

        if (dist + radius > _config.UniverseRadius - PackMargin)
        {
            return false;
        }

        return true;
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

        for (int attempt = 0; attempt < 6; attempt++)
        {
            bool overlaps = false;
            for (int i = 0; i < placements.Count; i++)
            {
                (Vector2D otherPos, double otherRadius) = placements[i];
                double minSeparation = resolvedRadius + otherRadius + PackMargin;
                if ((resolvedPosition - otherPos).Length < minSeparation)
                {
                    overlaps = true;
                    resolvedRadius = System.Math.Max(MinEnemyRadius, resolvedRadius * 0.9);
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

    private static int HashSeed(int seed, int attempt) =>
        unchecked(seed * 397 ^ attempt * 7919);
}
