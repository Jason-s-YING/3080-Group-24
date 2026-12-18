using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Patterns;
using Osmos.Core.Stage;

namespace Osmos.Tests.Models;

[TestFixture]
public sealed class ThreatAndStageTests
{
    [TestCase(10.0, 20.0, OrbThreatLevel.SmallerPrey)]
    [TestCase(20.0, 20.0, OrbThreatLevel.LargerHazard)]
    [TestCase(25.0, 20.0, OrbThreatLevel.LargerHazard)]
    public void T12_EnemyThreatClassification(double enemyRadius, double playerRadius, OrbThreatLevel expected)
    {
        var player = new PlayerOrb(1, Vector2D.Zero, Vector2D.Zero, playerRadius);
        var enemy = new EnemyOrb(2, new Vector2D(100.0, 0.0), Vector2D.Zero, enemyRadius);

        Assert.That(enemy.GetThreatRelativeTo(player), Is.EqualTo(expected));
    }

    [Test]
    public void StageBuilder_F1O_HasZeroInitialOverlapsAndWinnableMass()
    {
        var builder = new ForceReceptionStageBuilder(new DefaultOrbFactory(), UniverseConfig.F1O);
        GameWorld world = builder.Build();

        Assert.That(world.Config.UniverseRadius, Is.EqualTo(1000.0).Within(1e-12));
        Assert.That(world.Sun, Is.Not.Null);
        Assert.That(world.Sun!.Position, Is.EqualTo(Vector2D.Zero));
        Assert.That(world.Sun.Radius, Is.EqualTo(90.0).Within(1e-12));
        Assert.That(world.Sun.Velocity, Is.EqualTo(Vector2D.Zero));

        Assert.That(world.Player, Is.Not.Null);
        Assert.That(world.Player!.Position.X, Is.EqualTo(420.0).Within(1e-9));
        Assert.That(world.Player.Position.Y, Is.EqualTo(0.0).Within(1e-9));
        Assert.That(world.Player.Radius, Is.EqualTo(30.0).Within(1e-12));

        List<OrbBase> enemies = world.Orbs.Where(o => o.Kind == OrbKind.Enemy).ToList();
        Assert.That(enemies, Has.Count.EqualTo(38));

        AssertNoOverlaps(world.Orbs.ToList());

        double nonSunMass = world.Orbs.Where(o => o.Kind != OrbKind.Sun).Sum(o => o.Mass);
        double winMass = System.Math.PI * UniverseConfig.F1O.VictoryRadius * UniverseConfig.F1O.VictoryRadius;
        Assert.That(nonSunMass, Is.GreaterThan(1.6 * winMass));
    }

    [TestCase(1)]
    [TestCase(42)]
    [TestCase(3080)]
    [TestCase(99991)]
    public void StageBuilder_Random_CountRangeNoOverlapsPlayerRadiusMassBudget(int seed)
    {
        var config = UniverseConfig.Big with { StageSeed = seed };
        var builder = new RandomStageBuilder(new DefaultOrbFactory(), config);
        GameWorld world = builder.Build();

        Assert.That(world.Config.UniverseRadius, Is.EqualTo(4000.0).Within(1e-12));
        Assert.That(world.Config.SolarMu, Is.EqualTo(1.2e6).Within(1e-9));

        Assert.That(world.Player, Is.Not.Null);
        Assert.That(world.Player!.Radius, Is.EqualTo(30.0).Within(1e-12));

        double playerOrbit = world.Player.Position.Length;
        Assert.That(playerOrbit, Is.GreaterThanOrEqualTo(config.PlayerOrbitMin - 1e-6));
        Assert.That(playerOrbit, Is.LessThanOrEqualTo(config.PlayerOrbitMax + 1e-6));

        List<OrbBase> enemies = world.Orbs.Where(o => o.Kind == OrbKind.Enemy).ToList();
        Assert.That(enemies.Count, Is.InRange(RandomStageBuilder.MinEnemyCount, RandomStageBuilder.MaxEnemyCount));

        foreach (OrbBase enemy in enemies)
        {
            Assert.That(enemy.Radius, Is.GreaterThanOrEqualTo(RandomStageBuilder.MinEnemyRadius - 1e-9));
            Assert.That(enemy.Radius, Is.LessThanOrEqualTo(RandomStageBuilder.MaxEnemyRadius + 1e-9));
        }

        AssertNoOverlaps(world.Orbs.ToList());
        AssertRadialSizeBias(enemies);

        double nonSunMass = world.Orbs.Where(o => o.Kind != OrbKind.Sun).Sum(o => o.Mass);
        double winMass = System.Math.PI * config.VictoryRadius * config.VictoryRadius;
        Assert.That(nonSunMass, Is.GreaterThanOrEqualTo(RandomStageBuilder.MassBudgetFactor * winMass - 1e-6));
    }

    [Test]
    public void ThreatBrightness_SameSizeDim_FarBright()
    {
        double same = ThreatBrightness.Evaluate(22.0, 22.0);
        Assert.That(same, Is.EqualTo(ThreatBrightness.MinBrightness).Within(1e-12));

        double far = ThreatBrightness.Evaluate(22.0 * System.Math.E, 22.0);
        Assert.That(far, Is.EqualTo(ThreatBrightness.MaxBrightness).Within(1e-12));

        double mid = ThreatBrightness.Evaluate(22.0 * System.Math.Sqrt(System.Math.E), 22.0);
        Assert.That(mid, Is.GreaterThan(same));
        Assert.That(mid, Is.LessThan(far));
    }

    /// <summary>
    /// Soft check: mean radius in the outer half of the arena should exceed the inner half
    /// (radial size bias — small near sun, large outer).
    /// </summary>
    private static void AssertRadialSizeBias(List<OrbBase> enemies)
    {
        double midR = 0.5 * (90.0 + 4000.0);
        var inner = enemies.Where(e => e.Position.Length < midR).Select(e => e.Radius).ToList();
        var outer = enemies.Where(e => e.Position.Length >= midR).Select(e => e.Radius).ToList();
        Assert.That(inner, Is.Not.Empty);
        Assert.That(outer, Is.Not.Empty);
        Assert.That(outer.Average(), Is.GreaterThan(inner.Average()));
    }

    private static void AssertNoOverlaps(List<OrbBase> all)
    {
        for (int i = 0; i < all.Count; i++)
        {
            for (int j = i + 1; j < all.Count; j++)
            {
                double distance = (all[i].Position - all[j].Position).Length;
                double minSep = all[i].Radius + all[j].Radius;
                Assert.That(distance, Is.GreaterThanOrEqualTo(minSep - 1e-9),
                    $"Overlap between orb {all[i].Id} and {all[j].Id}");
            }
        }
    }
}
