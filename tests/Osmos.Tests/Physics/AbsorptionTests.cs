using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Physics;

namespace Osmos.Tests.Physics;

[TestFixture]
public sealed class AbsorptionTests
{
    private static readonly UniverseConfig Config = UniverseConfig.Default;
    private readonly ContinuousAbsorptionPolicy _policy = new();

    [Test]
    public void T04_SunStaticInvariance_AfterAbsorbingFastOrb()
    {
        var sun = new SunOrb(1, Vector2D.Zero, Config.SunRadius);
        var prey = new EnemyOrb(2, new Vector2D(50.0, 0.0), new Vector2D(400.0, 120.0), 20.0);
        double sunMassBefore = sun.Mass;

        _policy.Resolve([sun, prey], Config);

        Assert.That(prey.IsDestroyed, Is.True);
        Assert.That(sun.Position.X, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(sun.Position.Y, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(sun.Velocity.X, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(sun.Velocity.Y, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(sun.Mass, Is.EqualTo(sunMassBefore + System.Math.PI * 20.0 * 20.0).Within(1e-9));
    }

    [Test]
    public void T05_MomentumConservation_OnAbsorption()
    {
        var absorber = new EnemyOrb(1, new Vector2D(0.0, 0.0), new Vector2D(10.0, 0.0), 20.0);
        var prey = new EnemyOrb(2, new Vector2D(25.0, 0.0), new Vector2D(-4.0, 3.0), 10.0);

        Vector2D momentumBefore = absorber.Velocity * absorber.Mass + prey.Velocity * prey.Mass;
        double massBefore = absorber.Mass + prey.Mass;

        _policy.Resolve([absorber, prey], Config);

        Vector2D momentumAfter = absorber.IsDestroyed
            ? Vector2D.Zero
            : absorber.Velocity * absorber.Mass;
        if (!prey.IsDestroyed)
        {
            momentumAfter += prey.Velocity * prey.Mass;
        }

        double massAfter = (absorber.IsDestroyed ? 0.0 : absorber.Mass) + (prey.IsDestroyed ? 0.0 : prey.Mass);

        Assert.That((momentumAfter - momentumBefore).Length, Is.LessThan(1e-9));
        Assert.That(massAfter, Is.EqualTo(massBefore).Within(1e-9));
    }

    [Test]
    public void T06_ContinuousPartialTangentAbsorption()
    {
        // Choose radii/distance so sqrt(S) < d < rA+rB.
        double rA = 20.0;
        double rB = 12.0;
        double s = rA * rA + rB * rB;
        double d = (System.Math.Sqrt(s) + (rA + rB)) * 0.5;
        Assert.That(d, Is.GreaterThan(System.Math.Sqrt(s)));
        Assert.That(d, Is.LessThan(rA + rB));

        var absorber = new EnemyOrb(1, new Vector2D(0.0, 0.0), new Vector2D(1.0, 0.0), rA);
        var prey = new EnemyOrb(2, new Vector2D(d, 0.0), new Vector2D(-1.0, 0.0), rB);

        _policy.Resolve([absorber, prey], Config);

        Assert.That(absorber.IsDestroyed, Is.False);
        Assert.That(prey.IsDestroyed, Is.False);
        Assert.That(absorber.Radius + prey.Radius, Is.EqualTo(d).Within(1e-9));
        Assert.That(
            absorber.Radius * absorber.Radius + prey.Radius * prey.Radius,
            Is.EqualTo(s).Within(1e-9));
    }

    [Test]
    public void T07_CompleteAbsorptionThreshold()
    {
        // d <= sqrt(S) forces complete absorption.
        double rA = 20.0;
        double rB = 12.0;
        double s = rA * rA + rB * rB;
        double d = System.Math.Sqrt(s) * 0.5;

        var absorber = new EnemyOrb(1, new Vector2D(0.0, 0.0), Vector2D.Zero, rA);
        var prey = new EnemyOrb(2, new Vector2D(d, 0.0), new Vector2D(5.0, 0.0), rB);
        double massBefore = absorber.Mass + prey.Mass;

        _policy.Resolve([absorber, prey], Config);

        Assert.That(prey.IsDestroyed, Is.True);
        Assert.That(absorber.IsDestroyed, Is.False);
        Assert.That(absorber.Mass, Is.EqualTo(massBefore).Within(1e-9));
    }

    [Test]
    public void T07_CompleteAbsorption_WhenMinorRadiusWouldDropBelowMin()
    {
        // Overlap deep enough that solved rB' <= 2.0.
        var absorber = new EnemyOrb(1, new Vector2D(0.0, 0.0), Vector2D.Zero, 30.0);
        var prey = new EnemyOrb(2, new Vector2D(31.5, 0.0), Vector2D.Zero, 3.0);

        _policy.Resolve([absorber, prey], Config);

        Assert.That(prey.IsDestroyed, Is.True);
        Assert.That(absorber.Radius, Is.GreaterThan(30.0));
    }
}
