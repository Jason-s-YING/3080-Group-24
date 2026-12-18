namespace Osmos.Core.Models;

/// <summary>
/// Pure size-gap brightness for enemy visuals: keep Purple/Red threat hues,
/// dim when radii are similar, bright when far apart.
/// δ = |ln(r_e / r_p)| → smoothclamp to [MinBrightness, MaxBrightness].
/// </summary>
public static class ThreatBrightness
{
    public const double MinBrightness = 0.35;
    public const double MaxBrightness = 1.0;

    /// <summary>|ln| gap at which brightness reaches <see cref="MaxBrightness"/>.</summary>
    public const double FarDelta = 1.0;

    public static double Evaluate(double enemyRadius, double playerRadius)
    {
        if (enemyRadius <= 0.0 || playerRadius <= 0.0)
        {
            return MaxBrightness;
        }

        double delta = System.Math.Abs(System.Math.Log(enemyRadius / playerRadius));
        double t = SmoothClamp01(delta / FarDelta);
        return MinBrightness + (MaxBrightness - MinBrightness) * t;
    }

    /// <summary>Hermite smoothstep of a clamped [0,1] input.</summary>
    public static double SmoothClamp01(double x)
    {
        double t = System.Math.Clamp(x, 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }
}
