using System.Windows.Media;
using Osmos.Core.Models;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// GoF Flyweight (US-08 / lecA_pattern sharing): intrinsic color brushes shared across all orb visuals.
/// </summary>
public sealed class OrbBrushFlyweight
{
    public static OrbBrushFlyweight Instance { get; } = new();

    private OrbBrushFlyweight()
    {
        PlayerCore = Freeze(Color.FromRgb(0x3B, 0x82, 0xF6));
        PlayerHighlight = Freeze(Color.FromRgb(0x93, 0xC5, 0xFD));
        SunCore = Freeze(Color.FromRgb(0xF9, 0x73, 0x16));
        SunGlow = Freeze(Color.FromRgb(0xFD, 0xE0, 0x47));
        EnemyPrey = Freeze(Color.FromRgb(0xA8, 0x55, 0xF7));
        EnemyHazard = Freeze(Color.FromRgb(0xEF, 0x44, 0x44));
        UniverseRing = Freeze(Color.FromRgb(0x47, 0x55, 0x69));
        Background = Freeze(Color.FromRgb(0x0B, 0x12, 0x20));
    }

    public SolidColorBrush PlayerCore { get; }
    public SolidColorBrush PlayerHighlight { get; }
    public SolidColorBrush SunCore { get; }
    public SolidColorBrush SunGlow { get; }
    public SolidColorBrush EnemyPrey { get; }
    public SolidColorBrush EnemyHazard { get; }
    public SolidColorBrush UniverseRing { get; }
    public SolidColorBrush Background { get; }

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

    private static SolidColorBrush Freeze(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
