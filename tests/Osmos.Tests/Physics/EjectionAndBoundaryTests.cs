using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Patterns;
using Osmos.Core.Physics;

namespace Osmos.Tests.Physics;

[TestFixture]
public sealed class EjectionAndBoundaryTests
{
    private static readonly UniverseConfig Config = UniverseConfig.Default;

    [Test]
    public void T08_LeftClickPropulsionAndRecoil_MomentumConserved()
    {
        var factory = new DefaultOrbFactory();
        var player = new PlayerOrb(1, new Vector2D(100.0, 0.0), new Vector2D(5.0, 2.0), 22.0);
        Vector2D momentumBefore = player.Velocity * player.Mass;
        double massBefore = player.Mass;

        EnemyOrb? ejected = player.TrySplitAndEject(new Vector2D(200.0, 0.0), Config, factory);

        Assert.That(ejected, Is.Not.Null);
        double alpha = Config.EjectionMassFraction;
        Assert.That(player.Mass, Is.EqualTo((1.0 - alpha) * massBefore).Within(1e-9));
        Assert.That(ejected!.Mass, Is.EqualTo(alpha * massBefore).Within(1e-9));

        Vector2D momentumAfter = player.Velocity * player.Mass + ejected.Velocity * ejected.Mass;
        Assert.That((momentumAfter - momentumBefore).Length, Is.LessThan(1e-9));

        // Recoil opposite aim (+X).
        Assert.That(player.Velocity.X, Is.LessThan(5.0));
        Assert.That(ejected.Velocity.X, Is.GreaterThan(player.Velocity.X));
    }

    [Test]
    public void T09_AntiSelfAbsorptionClearance_AfterEjection()
    {
        var factory = new DefaultOrbFactory();
        var player = new PlayerOrb(1, new Vector2D(200.0, 0.0), new Vector2D(0.0, 40.0), 22.0);
        EnemyOrb? ejected = player.TrySplitAndEject(new Vector2D(400.0, 0.0), Config, factory);
        Assert.That(ejected, Is.Not.Null);

        double clearance = (ejected!.Position - player.Position).Length - player.Radius - ejected.Radius;
        Assert.That(clearance, Is.EqualTo(Config.EjectionSpawnGap).Within(1e-9));

        var policy = new ContinuousAbsorptionPolicy();
        var integrator = new VelocityVerletIntegrator();
        List<OrbBase> orbs = [player, ejected];
        for (int i = 0; i < 10; i++)
        {
            integrator.Step(orbs, Config, Config.FixedDt);
            policy.Resolve(orbs, Config);
        }

        Assert.That(player.IsDestroyed, Is.False);
        Assert.That(ejected.IsDestroyed, Is.False);
        Assert.That((ejected.Position - player.Position).Length, Is.GreaterThan(player.Radius + ejected.Radius));
    }

    [Test]
    public void T10_ClickSpamAndZeroVectorGuards()
    {
        var factory = new DefaultOrbFactory();
        var tiny = new PlayerOrb(1, new Vector2D(50.0, 0.0), Vector2D.Zero, Config.MinEjectableRadius);
        Assert.That(tiny.TrySplitAndEject(new Vector2D(80.0, 0.0), Config, factory), Is.Null);

        var player = new PlayerOrb(2, new Vector2D(50.0, 0.0), new Vector2D(1.0, 0.0), 22.0);
        Assert.That(player.TrySplitAndEject(player.Position, Config, factory), Is.Null);
        Assert.That(double.IsNaN(player.Velocity.X), Is.False);
        Assert.That(double.IsInfinity(player.Mass), Is.False);
        Assert.That(player.Mass, Is.EqualTo(System.Math.PI * 22.0 * 22.0).Within(1e-9));
    }

    [Test]
    public void T11_UniverseBoundaryErosionAndRemoval()
    {
        var resolver = new BoundaryResolver();

        // Partial erosion: d + r > 1000, d < 1000, r' > 2.
        var eroding = new EnemyOrb(1, new Vector2D(990.0, 0.0), Vector2D.Zero, 20.0);
        resolver.Resolve([eroding], Config);
        Assert.That(eroding.IsDestroyed, Is.False);
        Assert.That(eroding.Radius, Is.EqualTo(10.0).Within(1e-12));

        // Destroyed when eroded radius <= r_min.
        var doomed = new EnemyOrb(2, new Vector2D(999.0, 0.0), Vector2D.Zero, 5.0);
        resolver.Resolve([doomed], Config);
        Assert.That(doomed.IsDestroyed, Is.True);

        // Destroyed when center is outside/on boundary.
        var outside = new EnemyOrb(3, new Vector2D(1000.0, 0.0), Vector2D.Zero, 10.0);
        resolver.Resolve([outside], Config);
        Assert.That(outside.IsDestroyed, Is.True);
    }
}
