namespace Osmos.Core.Models;

/// <summary>
/// Immutable physics, stage, and camera configuration.
/// <see cref="F1O"/> keeps the course-scale Seed=3080 layout; <see cref="Big"/> is the 4× Random arena.
/// </summary>
public sealed record UniverseConfig
{
    /// <summary>Course-scale universe radius used by F1O / Seed=3080.</summary>
    public const double CourseUniverseRadius = 1000.0;

    public double UniverseRadius { get; init; } = CourseUniverseRadius;
    public double SunRadius { get; init; } = 90.0;
    public double SolarMu { get; init; } = 1.2e6;
    public double GravitySofteningRadius { get; init; } = 1.0;

    public double FixedDt { get; init; } = 1.0 / 120.0;
    public double MaxFrameDelta { get; init; } = 0.05;
    public double MinAliveRadius { get; init; } = 2.0;

    public double PlayerStartOrbitRadius { get; init; } = 420.0;
    public double PlayerStartRadius { get; init; } = 30.0;
    public double VictoryRadius { get; init; } = 80.0;

    /// <summary>Random-stage player orbit annulus (scaled with universe size).</summary>
    public double PlayerOrbitMin { get; init; } = 350.0;

    /// <summary>Random-stage player orbit annulus (scaled with universe size).</summary>
    public double PlayerOrbitMax { get; init; } = 500.0;

    public double EjectionMassFraction { get; init; } = 0.04;
    public double EjectionRelativeSpeed { get; init; } = 260.0;
    public double MinEjectableRadius { get; init; } = 6.0;
    public double EjectionSpawnGap { get; init; } = 1.5;
    public double MinAimDistance { get; init; } = 1e-3;

    public double DefaultZoom { get; init; } = 0.45;
    public double MinZoom { get; init; } = 0.35;
    public double MaxZoom { get; init; } = 3.0;
    public double ZoomStepFactor { get; init; } = 1.12;

    public int StageSeed { get; init; } = 3080;

    /// <summary>F1O / course-scale preset (R=1000). Alias of <see cref="Default"/>.</summary>
    public static UniverseConfig F1O { get; } = new();

    /// <summary>Course-scale default — keeps existing F1O tests and Seed=3080 layout.</summary>
    public static UniverseConfig Default { get; } = F1O;

    /// <summary>
    /// 4× Random/Big arena: R=4000, orbit/spawn bands ×4, orb radii unchanged, μ unchanged.
    /// Camera DefaultZoom retuned so the larger arena still frames on load.
    /// </summary>
    public static UniverseConfig Big { get; } = new()
    {
        UniverseRadius = 4.0 * CourseUniverseRadius,
        PlayerStartOrbitRadius = 4.0 * 420.0,
        PlayerOrbitMin = 4.0 * 350.0,
        PlayerOrbitMax = 4.0 * 500.0,
        // Adaptive scale already divides by R; slightly higher z0 tightens the frame
        // so the denser 150–180 field reads clearly without cropping the boundary.
        DefaultZoom = 0.52,
        MinZoom = 0.28,
        MaxZoom = 3.0,
        StageSeed = 0
    };
}
