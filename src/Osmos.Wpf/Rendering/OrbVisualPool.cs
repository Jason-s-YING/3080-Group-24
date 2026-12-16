using System.Windows.Controls;
using System.Windows.Shapes;
using Osmos.Core.Camera;
using Osmos.Core.Events;
using Osmos.Core.Models;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// Pools / reuses Ellipse shapes so the canvas does not allocate per frame (US-08).
/// </summary>
public sealed class OrbVisualPool
{
    private readonly Canvas _canvas;
    private readonly OrbBrushFlyweight _brushes;
    private readonly List<Ellipse> _pool = new();
    private readonly Ellipse _universeRing;

    public OrbVisualPool(Canvas canvas, OrbBrushFlyweight brushes)
    {
        _canvas = canvas;
        _brushes = brushes;

        _universeRing = new Ellipse
        {
            Stroke = _brushes.UniverseRing,
            StrokeThickness = 1.5,
            Fill = null,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(_universeRing);
    }

    public void Render(GameSnapshot snapshot, Camera2D camera)
    {
        EnsureCapacity(snapshot.Orbs.Count);

        double univScreenR = camera.WorldRadiusToScreen(camera.Config.UniverseRadius);
        var univCenter = camera.WorldToScreen(Osmos.Core.Math.Vector2D.Zero);
        _universeRing.Width = univScreenR * 2.0;
        _universeRing.Height = univScreenR * 2.0;
        Canvas.SetLeft(_universeRing, univCenter.X - univScreenR);
        Canvas.SetTop(_universeRing, univCenter.Y - univScreenR);

        int i = 0;
        for (; i < snapshot.Orbs.Count; i++)
        {
            OrbBase orb = snapshot.Orbs[i];
            Ellipse ellipse = _pool[i];
            ellipse.Visibility = System.Windows.Visibility.Visible;

            double r = camera.WorldRadiusToScreen(orb.Radius);
            var screen = camera.WorldToScreen(orb.Position);
            ellipse.Width = System.Math.Max(1.0, r * 2.0);
            ellipse.Height = ellipse.Width;
            ellipse.Fill = _brushes.BrushFor(orb, snapshot.Player);
            Canvas.SetLeft(ellipse, screen.X - r);
            Canvas.SetTop(ellipse, screen.Y - r);

            // Keep sun behind others, player on top within the active set.
            Panel.SetZIndex(ellipse, orb.Kind switch
            {
                OrbKind.Sun => 0,
                OrbKind.Enemy => 1,
                OrbKind.Player => 2,
                _ => 1
            });
        }

        for (; i < _pool.Count; i++)
        {
            _pool[i].Visibility = System.Windows.Visibility.Collapsed;
        }
    }

    private void EnsureCapacity(int count)
    {
        while (_pool.Count < count)
        {
            var ellipse = new Ellipse
            {
                StrokeThickness = 0,
                IsHitTestVisible = false
            };
            _pool.Add(ellipse);
            _canvas.Children.Add(ellipse);
        }
    }
}
