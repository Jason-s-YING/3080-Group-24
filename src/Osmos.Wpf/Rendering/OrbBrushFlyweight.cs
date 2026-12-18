using System.Windows;
using System.Windows.Media;
using Osmos.Core.Models;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// GoF Flyweight (US-08 / lecA_pattern sharing): shared radial-gradient brushes matching Osmos' soft mote look.
/// Trailer-like core + rim + aura stops — presentation only.
/// </summary>
public sealed class OrbBrushFlyweight
{
    public static OrbBrushFlyweight Instance { get; } = new();

    private OrbBrushFlyweight()
    {
        // Solid fallbacks kept for stroke/universe chrome.
        PlayerCore = FreezeSolid(Color.FromRgb(0x4A, 0xC4, 0xFF));
        PlayerHighlight = FreezeSolid(Color.FromRgb(0xC8, 0xF0, 0xFF));
        SunCore = FreezeSolid(Color.FromRgb(0xFF, 0x8A, 0x2B));
        SunGlow = FreezeSolid(Color.FromRgb(0xFF, 0xC8, 0x5A));
        EnemyPrey = FreezeSolid(Color.FromRgb(0xA8, 0x55, 0xF7));
        EnemyHazard = FreezeSolid(Color.FromRgb(0xFF, 0x4A, 0x4A));
        UniverseRing = FreezeSolid(Color.FromArgb(0x55, 0x9A, 0xB0, 0xC8));
        Background = FreezeSolid(Color.FromRgb(0x02, 0x04, 0x0C));

        PlayerFill = FreezeRadial(
            Color.FromRgb(0xFF, 0xFA, 0xFF),
            Color.FromArgb(0xF0, 0x7A, 0xE0, 0xFF),
            Color.FromArgb(0xC8, 0x28, 0x88, 0xF0),
            Color.FromArgb(0x00, 0x12, 0x40, 0x90),
            highlightOrigin: new Point(0.30, 0.26),
            midStop: 0.34,
            midColor: Color.FromArgb(0xFF, 0xB8, 0xF0, 0xFF),
            rimStop: 0.72);

        PlayerAura = FreezeRadial(
            Color.FromArgb(0x70, 0xA0, 0xF0, 0xFF),
            Color.FromArgb(0x38, 0x48, 0xB0, 0xFF),
            Color.FromArgb(0x10, 0x18, 0x50, 0xA0),
            Color.FromArgb(0x00, 0x00, 0x00, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.40);

        PlayerRim = FreezeSolid(Color.FromArgb(0x55, 0xC0, 0xF0, 0xFF));

        SunFill = FreezeRadial(
            Color.FromRgb(0xFF, 0xFC, 0xF0),
            Color.FromArgb(0xF0, 0xFF, 0xC0, 0x60),
            Color.FromArgb(0xD0, 0xFF, 0x70, 0x18),
            Color.FromArgb(0x00, 0xC0, 0x28, 0x08),
            highlightOrigin: new Point(0.36, 0.30),
            midStop: 0.40,
            midColor: Color.FromArgb(0xFF, 0xFF, 0x8A, 0x2A),
            rimStop: 0.74);

        SunAura = FreezeRadial(
            Color.FromArgb(0x88, 0xFF, 0xC0, 0x50),
            Color.FromArgb(0x48, 0xFF, 0x80, 0x28),
            Color.FromArgb(0x18, 0xD0, 0x48, 0x18),
            Color.FromArgb(0x00, 0x40, 0x10, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.42);

        SunHaloInner = FreezeRadial(
            Color.FromArgb(0x55, 0xFF, 0xE0, 0x90),
            Color.FromArgb(0x30, 0xFF, 0xA0, 0x40),
            Color.FromArgb(0x10, 0xFF, 0x60, 0x18),
            Color.FromArgb(0x00, 0x80, 0x20, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.45);

        SunHaloMid = FreezeRadial(
            Color.FromArgb(0x38, 0xFF, 0xB0, 0x40),
            Color.FromArgb(0x18, 0xFF, 0x70, 0x20),
            Color.FromArgb(0x08, 0xC0, 0x40, 0x10),
            Color.FromArgb(0x00, 0x40, 0x10, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.50);

        SunHaloOuter = FreezeRadial(
            Color.FromArgb(0x22, 0xFF, 0x90, 0x30),
            Color.FromArgb(0x10, 0xE0, 0x50, 0x18),
            Color.FromArgb(0x05, 0x80, 0x20, 0x10),
            Color.FromArgb(0x00, 0x20, 0x08, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.55);

        SunRim = FreezeSolid(Color.FromArgb(0x70, 0xFF, 0xD0, 0x80));

        PreyFill = FreezeRadial(
            Color.FromRgb(0xFA, 0xF0, 0xFF),
            Color.FromArgb(0xE8, 0xC0, 0x84, 0xFC),
            Color.FromArgb(0xB8, 0x93, 0x33, 0xEA),
            Color.FromArgb(0x00, 0x4C, 0x1D, 0x95),
            highlightOrigin: new Point(0.32, 0.28),
            midStop: 0.36,
            midColor: Color.FromArgb(0xF5, 0xD8, 0xB4, 0xFE),
            rimStop: 0.72);

        PreyAura = FreezeRadial(
            Color.FromArgb(0x58, 0xC0, 0x84, 0xFC),
            Color.FromArgb(0x2C, 0x93, 0x33, 0xEA),
            Color.FromArgb(0x0A, 0x4C, 0x1D, 0x95),
            Color.FromArgb(0x00, 0x00, 0x00, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.42);

        PreyRim = FreezeSolid(Color.FromArgb(0x58, 0xD8, 0xB4, 0xFE));

        HazardFill = FreezeRadial(
            Color.FromRgb(0xFF, 0xE8, 0xD8),
            Color.FromArgb(0xF0, 0xFF, 0x6A, 0x50),
            Color.FromArgb(0xB0, 0xD0, 0x22, 0x28),
            Color.FromArgb(0x00, 0x60, 0x08, 0x10),
            highlightOrigin: new Point(0.32, 0.28),
            midStop: 0.36,
            midColor: Color.FromArgb(0xFF, 0xFF, 0xA0, 0x70),
            rimStop: 0.72);

        HazardAura = FreezeRadial(
            Color.FromArgb(0x58, 0xFF, 0x70, 0x48),
            Color.FromArgb(0x28, 0xD0, 0x30, 0x28),
            Color.FromArgb(0x08, 0x60, 0x12, 0x14),
            Color.FromArgb(0x00, 0x00, 0x00, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.42);

        HazardRim = FreezeSolid(Color.FromArgb(0x50, 0xFF, 0x80, 0x60));

        StarDot = FreezeSolid(Color.FromArgb(0xBB, 0xD0, 0xE0, 0xF8));
        StarDim = FreezeSolid(Color.FromArgb(0x60, 0x78, 0x88, 0xB0));
        StarBright = FreezeSolid(Color.FromArgb(0xDD, 0xF0, 0xF8, 0xFF));
        OrbitHint = FreezeSolid(Color.FromArgb(0x40, 0xA8, 0xC8, 0xE0));
        SpaceVignette = FreezeRadial(
            Color.FromArgb(0x00, 0x02, 0x04, 0x0C),
            Color.FromArgb(0x00, 0x02, 0x04, 0x0C),
            Color.FromArgb(0x60, 0x00, 0x02, 0x08),
            Color.FromArgb(0xB8, 0x00, 0x00, 0x00),
            highlightOrigin: new Point(0.5, 0.5),
            midStop: 0.52);

        NebulaCool = FreezeRadial(
            Color.FromArgb(0x28, 0x28, 0x50, 0x90),
            Color.FromArgb(0x14, 0x18, 0x40, 0x70),
            Color.FromArgb(0x06, 0x08, 0x20, 0x40),
            Color.FromArgb(0x00, 0x02, 0x04, 0x0C),
            highlightOrigin: new Point(0.45, 0.42),
            midStop: 0.48);

        NebulaWarm = FreezeRadial(
            Color.FromArgb(0x22, 0x50, 0x28, 0x50),
            Color.FromArgb(0x10, 0x30, 0x18, 0x40),
            Color.FromArgb(0x05, 0x14, 0x10, 0x28),
            Color.FromArgb(0x00, 0x02, 0x04, 0x0C),
            highlightOrigin: new Point(0.55, 0.48),
            midStop: 0.50);

        NebulaViolet = FreezeRadial(
            Color.FromArgb(0x20, 0x40, 0x28, 0x70),
            Color.FromArgb(0x10, 0x24, 0x18, 0x50),
            Color.FromArgb(0x05, 0x10, 0x10, 0x30),
            Color.FromArgb(0x00, 0x02, 0x04, 0x0C),
            highlightOrigin: new Point(0.50, 0.50),
            midStop: 0.46);

        TrailPlayer = FreezeSolid(Color.FromArgb(0x70, 0xA0, 0xE8, 0xFF));
        TrailPrey = FreezeSolid(Color.FromArgb(0x4C, 0xB8, 0x78, 0xFF));
        TrailHazard = FreezeSolid(Color.FromArgb(0x45, 0xFF, 0x70, 0x50));
        GlitterHot = FreezeSolid(Color.FromArgb(0xEE, 0xE8, 0xF8, 0xFF));
        GlitterCool = FreezeSolid(Color.FromArgb(0xCC, 0x90, 0xD8, 0xFF));
        GlitterWarm = FreezeSolid(Color.FromArgb(0xDD, 0xFF, 0xC0, 0x80));
    }

    public SolidColorBrush PlayerCore { get; }
    public SolidColorBrush PlayerHighlight { get; }
    public SolidColorBrush SunCore { get; }
    public SolidColorBrush SunGlow { get; }
    public SolidColorBrush EnemyPrey { get; }
    public SolidColorBrush EnemyHazard { get; }
    public SolidColorBrush UniverseRing { get; }
    public SolidColorBrush Background { get; }
    public SolidColorBrush StarDot { get; }
    public SolidColorBrush StarDim { get; }
    public SolidColorBrush StarBright { get; }
    public SolidColorBrush OrbitHint { get; }
    public SolidColorBrush PlayerRim { get; }
    public SolidColorBrush SunRim { get; }
    public SolidColorBrush PreyRim { get; }
    public SolidColorBrush HazardRim { get; }
    public SolidColorBrush TrailPlayer { get; }
    public SolidColorBrush TrailPrey { get; }
    public SolidColorBrush TrailHazard { get; }
    public SolidColorBrush GlitterHot { get; }
    public SolidColorBrush GlitterCool { get; }
    public SolidColorBrush GlitterWarm { get; }

    public RadialGradientBrush PlayerFill { get; }
    public RadialGradientBrush PlayerAura { get; }
    public RadialGradientBrush SunFill { get; }
    public RadialGradientBrush SunAura { get; }
    public RadialGradientBrush SunHaloInner { get; }
    public RadialGradientBrush SunHaloMid { get; }
    public RadialGradientBrush SunHaloOuter { get; }
    public RadialGradientBrush PreyFill { get; }
    public RadialGradientBrush PreyAura { get; }
    public RadialGradientBrush HazardFill { get; }
    public RadialGradientBrush HazardAura { get; }
    public RadialGradientBrush SpaceVignette { get; }
    public RadialGradientBrush NebulaCool { get; }
    public RadialGradientBrush NebulaWarm { get; }
    public RadialGradientBrush NebulaViolet { get; }

    public Brush FillFor(OrbBase orb, PlayerOrb? player)
    {
        return orb.Kind switch
        {
            OrbKind.Player => PlayerFill,
            OrbKind.Sun => SunFill,
            OrbKind.Enemy => orb.GetThreatRelativeTo(player) == OrbThreatLevel.SmallerPrey
                ? PreyFill
                : HazardFill,
            _ => HazardFill
        };
    }

    public Brush AuraFor(OrbBase orb, PlayerOrb? player)
    {
        return orb.Kind switch
        {
            OrbKind.Player => PlayerAura,
            OrbKind.Sun => SunAura,
            OrbKind.Enemy => orb.GetThreatRelativeTo(player) == OrbThreatLevel.SmallerPrey
                ? PreyAura
                : HazardAura,
            _ => HazardAura
        };
    }

    public Brush RimFor(OrbBase orb, PlayerOrb? player)
    {
        return orb.Kind switch
        {
            OrbKind.Player => PlayerRim,
            OrbKind.Sun => SunRim,
            OrbKind.Enemy => orb.GetThreatRelativeTo(player) == OrbThreatLevel.SmallerPrey
                ? PreyRim
                : HazardRim,
            _ => HazardRim
        };
    }

    public Brush TrailFor(OrbBase orb, PlayerOrb? player)
    {
        return orb.Kind switch
        {
            OrbKind.Player => TrailPlayer,
            OrbKind.Enemy => orb.GetThreatRelativeTo(player) == OrbThreatLevel.SmallerPrey
                ? TrailPrey
                : TrailHazard,
            _ => TrailPrey
        };
    }

    /// <summary>Legacy solid brush API used by older call sites / tests of the flyweight.</summary>
    public SolidColorBrush BrushFor(OrbBase orb, PlayerOrb? player)
    {
        return orb.Kind switch
        {
            OrbKind.Player => PlayerCore,
            OrbKind.Sun => SunCore,
            OrbKind.Enemy => orb.GetThreatRelativeTo(player) == OrbThreatLevel.SmallerPrey
                ? EnemyPrey
                : EnemyHazard,
            _ => EnemyHazard
        };
    }

    private static SolidColorBrush FreezeSolid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static RadialGradientBrush FreezeRadial(
        Color highlight,
        Color mid,
        Color rim,
        Color edge,
        Point highlightOrigin,
        double midStop = 0.38,
        Color? midColor = null,
        double rimStop = 0.78)
    {
        var brush = new RadialGradientBrush
        {
            GradientOrigin = highlightOrigin,
            Center = new Point(0.5, 0.5),
            RadiusX = 0.56,
            RadiusY = 0.56,
            MappingMode = BrushMappingMode.RelativeToBoundingBox,
            SpreadMethod = GradientSpreadMethod.Pad
        };
        brush.GradientStops.Add(new GradientStop(highlight, 0.0));
        brush.GradientStops.Add(new GradientStop(midColor ?? mid, midStop * 0.48));
        brush.GradientStops.Add(new GradientStop(mid, midStop));
        brush.GradientStops.Add(new GradientStop(rim, rimStop));
        brush.GradientStops.Add(new GradientStop(edge, 1.0));
        brush.Freeze();
        return brush;
    }
}
