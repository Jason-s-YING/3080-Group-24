using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Camera;

/// <summary>
/// Bijective world ↔ screen projection with Y-flip (math +Y up → WPF +Y down).
/// Spec: PHYSICS_AND_GAMEPLAY_SPEC §1 / US-07.
/// </summary>
public sealed class Camera2D
{
    /// <summary>Zoom at which focus weight reaches 1.0 (full player tracking).</summary>
    public const double FocusBlendEndZoom = 1.2;

    public Camera2D(UniverseConfig? config = null)
    {
        Config = config ?? UniverseConfig.Default;
        Zoom = Config.DefaultZoom;
        Center = Vector2D.Zero;
        ViewportWidth = 1280.0;
        ViewportHeight = 720.0;
    }

    public UniverseConfig Config { get; private set; }

    /// <summary>
    /// Swap F1O ↔ Big camera limits / universe radius and reset to that preset's default zoom.
    /// </summary>
    public void ApplyConfig(UniverseConfig config)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        ResetZoom();
    }

    public double Zoom { get; private set; }

    public Vector2D Center { get; private set; }

    public double ViewportWidth { get; private set; }

    public double ViewportHeight { get; private set; }

    /// <summary>
    /// Adaptive pixel scale: s_eff(z) = z * min(W, H) / R_univ.
    /// </summary>
    public double EffectiveScale
    {
        get
        {
            double minDim = System.Math.Min(ViewportWidth, ViewportHeight);
            return Zoom * minDim / Config.UniverseRadius;
        }
    }

    public void SetViewport(double width, double height)
    {
        ViewportWidth = System.Math.Max(1.0, width);
        ViewportHeight = System.Math.Max(1.0, height);
    }

    public void SetZoom(double zoom)
    {
        Zoom = ClampZoom(zoom);
    }

    public void ResetZoom() => SetZoom(Config.DefaultZoom);

    /// <summary>
    /// Mouse-wheel zoom: notch &gt; 0 zooms in (×1.12^n), notch &lt; 0 zooms out.
    /// </summary>
    public void ApplyWheelNotches(int wheelNotches)
    {
        if (wheelNotches == 0)
        {
            return;
        }

        double factor = System.Math.Pow(Config.ZoomStepFactor, System.Math.Abs(wheelNotches));
        SetZoom(wheelNotches > 0 ? Zoom * factor : Zoom / factor);
    }

    /// <summary>
    /// Focus blend: at z ≤ z0 center stays at origin; above z0 blends toward player.
    /// w(z) = clamp((z - z0) / (1.2 - z0), 0, 1); c = w * p_player.
    /// </summary>
    public void UpdateFocus(Vector2D? playerPosition)
    {
        double w = FocusWeight(Zoom, Config);
        if (w <= 0.0 || playerPosition is null)
        {
            Center = Vector2D.Zero;
            return;
        }

        Center = playerPosition.Value * w;
    }

    public static double FocusWeight(double zoom, UniverseConfig? config = null)
    {
        UniverseConfig cfg = config ?? UniverseConfig.Default;
        double denom = FocusBlendEndZoom - cfg.DefaultZoom;
        if (denom <= 0.0)
        {
            return zoom > cfg.DefaultZoom ? 1.0 : 0.0;
        }

        return System.Math.Clamp((zoom - cfg.DefaultZoom) / denom, 0.0, 1.0);
    }

    public double ClampZoom(double zoom) =>
        System.Math.Clamp(zoom, Config.MinZoom, Config.MaxZoom);

    public Vector2D WorldToScreen(Vector2D world)
    {
        double s = EffectiveScale;
        double x = ViewportWidth * 0.5 + (world.X - Center.X) * s;
        double y = ViewportHeight * 0.5 - (world.Y - Center.Y) * s;
        return new Vector2D(x, y);
    }

    public Vector2D ScreenToWorld(Vector2D screen)
    {
        double s = EffectiveScale;
        double x = Center.X + (screen.X - ViewportWidth * 0.5) / s;
        double y = Center.Y - (screen.Y - ViewportHeight * 0.5) / s;
        return new Vector2D(x, y);
    }

    /// <summary>World-space radius → screen-space pixel radius.</summary>
    public double WorldRadiusToScreen(double worldRadius) => worldRadius * EffectiveScale;
}
