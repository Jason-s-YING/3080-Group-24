using System.Windows;
using System.Windows.Media;
using Osmos.Core.Math;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// WPF-only light camera punch on eject. Does not mutate Core <c>Camera2D</c>
/// (keeps Screen↔World bijection / T-14–T-15 intact).
/// </summary>
public sealed class CameraPunch
{
    private const double PunchPixels = 5.5;
    private const double DecayPerSecond = 14.0;

    private readonly TranslateTransform _transform = new();
    private double _ox;
    private double _oy;

    public CameraPunch(UIElement target)
    {
        target.RenderTransform = _transform;
    }

    /// <summary>Kick opposite the aim direction (recoil feel), screen-space.</summary>
    public void Kick(Vector2D playerWorld, Vector2D aimWorld)
    {
        Vector2D delta = aimWorld - playerWorld;
        double len = delta.Length;
        if (len < 1e-6)
        {
            _ox = 0.0;
            _oy = PunchPixels * 0.35;
        }
        else
        {
            // Screen Y is flipped vs world: punch opposite travel (same side as eject plume).
            _ox = (delta.X / len) * PunchPixels;
            _oy = -(delta.Y / len) * PunchPixels;
        }

        Apply();
    }

    public void Update(double dt)
    {
        if (System.Math.Abs(_ox) < 0.05 && System.Math.Abs(_oy) < 0.05)
        {
            if (_ox != 0.0 || _oy != 0.0)
            {
                _ox = 0.0;
                _oy = 0.0;
                Apply();
            }

            return;
        }

        double k = System.Math.Exp(-DecayPerSecond * dt);
        _ox *= k;
        _oy *= k;
        Apply();
    }

    private void Apply()
    {
        _transform.X = _ox;
        _transform.Y = _oy;
    }
}
