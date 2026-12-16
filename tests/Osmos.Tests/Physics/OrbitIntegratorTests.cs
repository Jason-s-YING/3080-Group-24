using Osmos.Core.Math;
using Osmos.Core.Models;
using Osmos.Core.Physics;

namespace Osmos.Tests.Physics;

[TestFixture]
public sealed class OrbitIntegratorTests
{
    private static readonly UniverseConfig Config = UniverseConfig.Default;

    [Test]
    public void T01_VerletCircularOrbitStability_Over60Seconds()
    {
        const double r0 = 420.0;
        var orb = new EnemyOrb(1, new Vector2D(r0, 0.0), SolarGravity.CircularOrbitVelocity(new Vector2D(r0, 0.0), Config.SolarMu), 10.0);
        var integrator = new VelocityVerletIntegrator();
        IReadOnlyList<OrbBase> orbs = [orb];

        double maxRelativeDrift = 0.0;
        int steps = (int)System.Math.Round(60.0 / Config.FixedDt);
        for (int i = 0; i < steps; i++)
        {
            integrator.Step(orbs, Config, Config.FixedDt);
            double drift = System.Math.Abs(orb.Position.Length - r0) / r0;
            if (drift > maxRelativeDrift)
            {
                maxRelativeDrift = drift;
            }
        }

        Assert.That(maxRelativeDrift, Is.LessThan(0.001));
    }

    [Test]
    public void T02_VerletVsExplicitEulerDriftBenchmark()
    {
        const double r0 = 420.0;
        double verletDrift = MeasureMaxRelativeDrift(new VelocityVerletIntegrator(), r0);
        double eulerDrift = MeasureMaxRelativeDrift(new ExplicitEulerIntegrator(), r0);

        TestContext.Out.WriteLine($"VelocityVerlet max relative drift = {verletDrift:E6}");
        TestContext.Out.WriteLine($"ExplicitEuler max relative drift = {eulerDrift:E6}");

        Assert.That(verletDrift, Is.LessThan(0.001));
        Assert.That(verletDrift, Is.LessThan(eulerDrift * 0.01));
        Assert.That(eulerDrift, Is.GreaterThan(verletDrift * 100.0));
    }

    [Test]
    public void T03_ZeroInterOrbGravity_OnlyCentralSolarAcceleration()
    {
        var a = new EnemyOrb(1, new Vector2D(300.0, 0.0), Vector2D.Zero, 12.0);
        var b = new EnemyOrb(2, new Vector2D(320.0, 0.0), Vector2D.Zero, 12.0);

        Vector2D expectedA = SolarGravity.AccelerationAt(a.Position, Config.SolarMu, Config.GravitySofteningRadius);
        Vector2D expectedB = SolarGravity.AccelerationAt(b.Position, Config.SolarMu, Config.GravitySofteningRadius);

        var integrator = new VelocityVerletIntegrator();
        integrator.Step([a, b], Config, Config.FixedDt);

        // After one step from rest, displacement direction must match solar (inward) acceleration only.
        Assert.That(a.Position.X, Is.LessThan(300.0));
        Assert.That(b.Position.X, Is.LessThan(320.0));
        Assert.That(a.Position.Y, Is.EqualTo(0.0).Within(1e-12));
        Assert.That(b.Position.Y, Is.EqualTo(0.0).Within(1e-12));

        // Mutual gravity would pull A outward (+X) and B inward more strongly; positions stay collinear on +X.
        double separationAfter = b.Position.X - a.Position.X;
        Assert.That(separationAfter, Is.GreaterThan(19.0));

        // Acceleration helper itself is purely central.
        Assert.That(expectedA.Y, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(expectedB.Y, Is.EqualTo(0.0).Within(1e-15));
        Assert.That(expectedA.X, Is.LessThan(0.0));
        Assert.That(expectedB.X, Is.LessThan(0.0));
    }

    private static double MeasureMaxRelativeDrift(IPhysicsIntegrator integrator, double r0)
    {
        var orb = new EnemyOrb(
            1,
            new Vector2D(r0, 0.0),
            SolarGravity.CircularOrbitVelocity(new Vector2D(r0, 0.0), Config.SolarMu),
            10.0);
        IReadOnlyList<OrbBase> orbs = [orb];

        double maxRelativeDrift = 0.0;
        int steps = (int)System.Math.Round(60.0 / Config.FixedDt);
        for (int i = 0; i < steps; i++)
        {
            integrator.Step(orbs, Config, Config.FixedDt);
            double drift = System.Math.Abs(orb.Position.Length - r0) / r0;
            if (drift > maxRelativeDrift)
            {
                maxRelativeDrift = drift;
            }
        }

        return maxRelativeDrift;
    }
}
