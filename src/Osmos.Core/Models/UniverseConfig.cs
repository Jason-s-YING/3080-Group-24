namespace Osmos.Core.Models;

/// <summary>
/// Immutable physics, stage, and camera configuration for Osmos stage F1O.
/// </summary>
public sealed record UniverseConfig
{
    public double UniverseRadius { get; init; } = 1000.0;
    public double SunRadius { get; init; } = 90.0;
    public double SolarMu { get; init; } = 1.2e6;
    public double GravitySofteningRadius { get; init; } = 1.0;

    public double FixedDt { get; init; } = 1.0 / 120.0;
    public double MaxFrameDelta { get; init; } = 0.05;
    public double MinAliveRadius { get; init; } = 2.0;

    public double PlayerStartOrbitRadius { get; init; } = 420.0;
    public double PlayerStartRadius { get; init; } = 22.0;
    public double VictoryRadius { get; init; } = 58.0;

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

    public static UniverseConfig Default { get; } = new();
}
