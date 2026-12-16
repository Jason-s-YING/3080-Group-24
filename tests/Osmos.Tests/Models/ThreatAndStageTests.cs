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
        var builder = new ForceReceptionStageBuilder(new DefaultOrbFactory(), UniverseConfig.Default);
        GameWorld world = builder.Build();

        Assert.That(world.Sun, Is.Not.Null);
        Assert.That(world.Sun!.Position, Is.EqualTo(Vector2D.Zero));
        Assert.That(world.Sun.Radius, Is.EqualTo(90.0).Within(1e-12));
        Assert.That(world.Sun.Velocity, Is.EqualTo(Vector2D.Zero));

        Assert.That(world.Player, Is.Not.Null);
        Assert.That(world.Player!.Position.X, Is.EqualTo(420.0).Within(1e-9));
        Assert.That(world.Player.Position.Y, Is.EqualTo(0.0).Within(1e-9));
        Assert.That(world.Player.Radius, Is.EqualTo(22.0).Within(1e-12));

        List<OrbBase> enemies = world.Orbs.Where(o => o.Kind == OrbKind.Enemy).ToList();
        Assert.That(enemies, Has.Count.EqualTo(38));

        List<OrbBase> all = world.Orbs.ToList();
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

        double nonSunMass = all.Where(o => o.Kind != OrbKind.Sun).Sum(o => o.Mass);
        double winMass = System.Math.PI * UniverseConfig.Default.VictoryRadius * UniverseConfig.Default.VictoryRadius;
        Assert.That(nonSunMass, Is.GreaterThan(1.6 * winMass));
    }
}
