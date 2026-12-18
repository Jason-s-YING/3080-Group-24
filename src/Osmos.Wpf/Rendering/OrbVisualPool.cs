using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Osmos.Core.Camera;
using Osmos.Core.Events;
using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// Pools / reuses Ellipse shapes so the canvas does not allocate per frame (US-08).
/// Soft aura + radial core + capped motion streaks (presentation only).
/// </summary>
public sealed class OrbVisualPool
{
    private const int StarCount = 260;
    private const int NebulaCount = 10;
    private const double AuraScale = 1.95;
    private const double SunAuraScale = 2.75;
    private const int MaxEnemyTrails = 18;
    private const double TrailMinSpeed = 28.0;

    private readonly Canvas _canvas;
    private readonly OrbBrushFlyweight _brushes;
    private readonly List<Ellipse> _auraPool = new();
    private readonly List<Ellipse> _corePool = new();
    private readonly List<Ellipse> _stars = new();
    private readonly List<Ellipse> _nebulae = new();
    private readonly Ellipse _universeRing;
    private readonly Ellipse _orbitHint;
    private readonly Rectangle _vignette;
    private readonly Ellipse _sunHaloOuter;
    private readonly Ellipse _sunHaloMid;
    private readonly Ellipse _sunHaloInner;
    private readonly List<Line> _trailPool = new();
    private readonly Dictionary<int, Vector2D> _prevScreen = new();
    private readonly List<(int Idx, double SpeedSq)> _trailCandidates = new();
    private readonly Random _starRng = new(3080);

    public OrbVisualPool(Canvas canvas, OrbBrushFlyweight brushes)
    {
        _canvas = canvas;
        _brushes = brushes;

        _vignette = new Rectangle
        {
            Fill = _brushes.SpaceVignette,
            IsHitTestVisible = false,
            Stretch = Stretch.Fill
        };
        Panel.SetZIndex(_vignette, -30);
        _canvas.Children.Add(_vignette);

        BuildNebulaWash();
        BuildStarfield();

        _sunHaloOuter = CreateSunHalo(_brushes.SunHaloOuter, -8);
        _sunHaloMid = CreateSunHalo(_brushes.SunHaloMid, -7);
        _sunHaloInner = CreateSunHalo(_brushes.SunHaloInner, -6);

        _universeRing = new Ellipse
        {
            Stroke = _brushes.UniverseRing,
            StrokeThickness = 1.25,
            StrokeDashArray = new DoubleCollection { 4, 6 },
            Fill = null,
            IsHitTestVisible = false,
            Opacity = 0.55
        };
        Panel.SetZIndex(_universeRing, -5);
        _canvas.Children.Add(_universeRing);

        _orbitHint = new Ellipse
        {
            Stroke = _brushes.OrbitHint,
            StrokeThickness = 1.0,
            StrokeDashArray = new DoubleCollection { 2, 8 },
            Fill = null,
            IsHitTestVisible = false,
            Opacity = 0.35,
            Visibility = Visibility.Collapsed
        };
        Panel.SetZIndex(_orbitHint, -4);
        _canvas.Children.Add(_orbitHint);

        // Player + capped enemies → MaxEnemyTrails + 1
        EnsureTrailCapacity(MaxEnemyTrails + 1);
    }

    public void Render(GameSnapshot snapshot, Camera2D camera)
    {
        LayoutBackdrop(camera);
        EnsureCapacity(snapshot.Orbs.Count);

        double univScreenR = camera.WorldRadiusToScreen(camera.Config.UniverseRadius);
        var univCenter = camera.WorldToScreen(Vector2D.Zero);
        _universeRing.Width = univScreenR * 2.0;
        _universeRing.Height = univScreenR * 2.0;
        Canvas.SetLeft(_universeRing, univCenter.X - univScreenR);
        Canvas.SetTop(_universeRing, univCenter.Y - univScreenR);

        UpdateOrbitHint(snapshot.Player, camera, univCenter);

        bool sunPlaced = false;
        _trailCandidates.Clear();
        int trailSlot = 0;

        int i = 0;
        for (; i < snapshot.Orbs.Count; i++)
        {
            OrbBase orb = snapshot.Orbs[i];
            Ellipse aura = _auraPool[i];
            Ellipse core = _corePool[i];
            aura.Visibility = Visibility.Visible;
            core.Visibility = Visibility.Visible;

            double r = camera.WorldRadiusToScreen(orb.Radius);
            var screen = camera.WorldToScreen(orb.Position);
            double auraMul = orb.Kind == OrbKind.Sun ? SunAuraScale : AuraScale;
            double auraR = System.Math.Max(2.0, r * auraMul);
            double coreR = System.Math.Max(1.0, r);

            // Size-gap brightness: Purple/Red hues stay; opacity tracks |ln(r_e/r_p)|.
            double brightness = 1.0;
            if (orb.Kind == OrbKind.Enemy && snapshot.Player is { IsDestroyed: false } player)
            {
                brightness = ThreatBrightness.Evaluate(orb.Radius, player.Radius);
            }

            if (orb.Kind == OrbKind.Sun)
            {
                PlaceSunHalos(screen, coreR);
                sunPlaced = true;
            }

            aura.Width = auraR * 2.0;
            aura.Height = aura.Width;
            aura.Fill = _brushes.AuraFor(orb, snapshot.Player);
            aura.Opacity = brightness;
            Canvas.SetLeft(aura, screen.X - auraR);
            Canvas.SetTop(aura, screen.Y - auraR);

            core.Width = coreR * 2.0;
            core.Height = core.Width;
            core.Fill = _brushes.FillFor(orb, snapshot.Player);
            core.Stroke = _brushes.RimFor(orb, snapshot.Player);
            core.StrokeThickness = System.Math.Clamp(coreR * 0.08, 0.6, 2.4);
            core.Opacity = brightness;
            Canvas.SetLeft(core, screen.X - coreR);
            Canvas.SetTop(core, screen.Y - coreR);

            int zBase = orb.Kind switch
            {
                OrbKind.Sun => 0,
                OrbKind.Enemy => 10,
                OrbKind.Player => 20,
                _ => 10
            };
            Panel.SetZIndex(aura, zBase);
            Panel.SetZIndex(core, zBase + 1);

            // Motion streaks: always player; enemies selected by speed (capped).
            // Draw before refreshing _prevScreen so streaks use last-frame positions.
            if (orb.Kind == OrbKind.Player && !orb.IsDestroyed)
            {
                trailSlot = DrawTrail(trailSlot, orb, screen, snapshot.Player, coreR);
            }
            else if (orb.Kind == OrbKind.Enemy && !orb.IsDestroyed)
            {
                double speedSq = orb.Velocity.LengthSquared;
                if (speedSq >= TrailMinSpeed * TrailMinSpeed)
                {
                    _trailCandidates.Add((i, speedSq));
                }
            }
        }

        if (!sunPlaced)
        {
            _sunHaloOuter.Visibility = Visibility.Collapsed;
            _sunHaloMid.Visibility = Visibility.Collapsed;
            _sunHaloInner.Visibility = Visibility.Collapsed;
        }

        // Sort enemies by speed desc, take top MaxEnemyTrails.
        if (_trailCandidates.Count > 1)
        {
            _trailCandidates.Sort(static (a, b) => b.SpeedSq.CompareTo(a.SpeedSq));
        }

        int enemyTrails = System.Math.Min(MaxEnemyTrails, _trailCandidates.Count);
        for (int t = 0; t < enemyTrails; t++)
        {
            int orbIndex = _trailCandidates[t].Idx;
            OrbBase orb = snapshot.Orbs[orbIndex];
            var screen = camera.WorldToScreen(orb.Position);
            double coreR = System.Math.Max(1.0, camera.WorldRadiusToScreen(orb.Radius));
            trailSlot = DrawTrail(trailSlot, orb, screen, snapshot.Player, coreR);
        }

        for (int t = trailSlot; t < _trailPool.Count; t++)
        {
            _trailPool[t].Visibility = Visibility.Collapsed;
        }

        // Refresh trail history after all streaks drawn.
        _prevScreen.Clear();
        for (int p = 0; p < snapshot.Orbs.Count; p++)
        {
            OrbBase orb = snapshot.Orbs[p];
            _prevScreen[orb.Id] = camera.WorldToScreen(orb.Position);
        }

        for (; i < _auraPool.Count; i++)
        {
            _auraPool[i].Visibility = Visibility.Collapsed;
            _corePool[i].Visibility = Visibility.Collapsed;
            _corePool[i].Stroke = null;
        }
    }

    private int DrawTrail(int slot, OrbBase orb, Vector2D screen, PlayerOrb? player, double coreR)
    {
        if (!_prevScreen.TryGetValue(orb.Id, out Vector2D prev))
        {
            return slot;
        }

        double dx = screen.X - prev.X;
        double dy = screen.Y - prev.Y;
        double distSq = dx * dx + dy * dy;
        if (distSq < 2.5 * 2.5)
        {
            return slot;
        }

        EnsureTrailCapacity(slot + 1);
        Line line = _trailPool[slot];
        double dist = System.Math.Sqrt(distSq);
        // Cap streak length so fast orbs don't paint the whole screen.
        double maxLen = System.Math.Clamp(coreR * 4.5, 10.0, 42.0);
        double scale = dist > maxLen ? maxLen / dist : 1.0;

        line.X1 = screen.X;
        line.Y1 = screen.Y;
        line.X2 = screen.X - dx * scale;
        line.Y2 = screen.Y - dy * scale;
        line.Stroke = _brushes.TrailFor(orb, player);
        line.StrokeThickness = System.Math.Clamp(coreR * 0.35, 1.2, 4.5);
        line.Opacity = orb.Kind == OrbKind.Player ? 0.55 : 0.32;
        line.Visibility = Visibility.Visible;
        return slot + 1;
    }

    private void PlaceSunHalos(Vector2D screen, double coreR)
    {
        PlaceHalo(_sunHaloOuter, screen, coreR * 5.2, 0.85);
        PlaceHalo(_sunHaloMid, screen, coreR * 3.6, 0.95);
        PlaceHalo(_sunHaloInner, screen, coreR * 2.5, 1.0);
    }

    private static void PlaceHalo(Ellipse halo, Vector2D screen, double radius, double opacity)
    {
        halo.Visibility = Visibility.Visible;
        halo.Opacity = opacity;
        halo.Width = radius * 2.0;
        halo.Height = halo.Width;
        Canvas.SetLeft(halo, screen.X - radius);
        Canvas.SetTop(halo, screen.Y - radius);
    }

    private Ellipse CreateSunHalo(Brush fill, int z)
    {
        var e = new Ellipse
        {
            Fill = fill,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
        Panel.SetZIndex(e, z);
        _canvas.Children.Add(e);
        return e;
    }

    private void UpdateOrbitHint(PlayerOrb? player, Camera2D camera, Vector2D univCenter)
    {
        if (player is null || player.IsDestroyed)
        {
            _orbitHint.Visibility = Visibility.Collapsed;
            return;
        }

        double orbitRWorld = player.Position.Length;
        if (orbitRWorld < 40.0)
        {
            _orbitHint.Visibility = Visibility.Collapsed;
            return;
        }

        double orbitR = camera.WorldRadiusToScreen(orbitRWorld);
        _orbitHint.Visibility = Visibility.Visible;
        _orbitHint.Width = orbitR * 2.0;
        _orbitHint.Height = orbitR * 2.0;
        Canvas.SetLeft(_orbitHint, univCenter.X - orbitR);
        Canvas.SetTop(_orbitHint, univCenter.Y - orbitR);
    }

    private void LayoutBackdrop(Camera2D camera)
    {
        double w = System.Math.Max(1.0, camera.ViewportWidth);
        double h = System.Math.Max(1.0, camera.ViewportHeight);
        _vignette.Width = w;
        _vignette.Height = h;
        Canvas.SetLeft(_vignette, 0);
        Canvas.SetTop(_vignette, 0);

        // Gentle parallax so the starfield/nebula feels alive without Core changes.
        double parallaxX = -camera.Center.X * camera.EffectiveScale * 0.04;
        double parallaxY = camera.Center.Y * camera.EffectiveScale * 0.04;
        double zoomBreath = 1.0 + (camera.Zoom - camera.Config.DefaultZoom) * 0.08;

        foreach (Ellipse nebula in _nebulae)
        {
            if (nebula.Tag is not string pack)
            {
                continue;
            }

            string[] parts = pack.Split('|');
            if (parts.Length < 5)
            {
                continue;
            }

            double bx = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            double by = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            double size = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
            double depth = double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);

            double x = bx * w + parallaxX * depth * 0.55;
            double y = by * h + parallaxY * depth * 0.55;
            x = ((x % w) + w) % w;
            y = ((y % h) + h) % h;

            double s = size * zoomBreath;
            nebula.Width = s;
            nebula.Height = s * (0.72 + depth * 0.18);
            Canvas.SetLeft(nebula, x - nebula.Width * 0.5);
            Canvas.SetTop(nebula, y - nebula.Height * 0.5);
        }

        foreach (Ellipse star in _stars)
        {
            if (star.Tag is not string pack)
            {
                continue;
            }

            string[] parts = pack.Split('|');
            if (parts.Length < 4)
            {
                continue;
            }

            double bx = double.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            double by = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            double size = double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
            double depth = double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);

            double x = bx * w + parallaxX * depth;
            double y = by * h + parallaxY * depth;
            x = ((x % w) + w) % w;
            y = ((y % h) + h) % h;

            double s = size * zoomBreath;
            star.Width = s;
            star.Height = s;
            Canvas.SetLeft(star, x);
            Canvas.SetTop(star, y);
        }
    }

    private void BuildNebulaWash()
    {
        Brush[] washes = { _brushes.NebulaCool, _brushes.NebulaWarm, _brushes.NebulaViolet };
        for (int i = 0; i < NebulaCount; i++)
        {
            double bx = _starRng.NextDouble();
            double by = _starRng.NextDouble();
            double size = 220.0 + _starRng.NextDouble() * 380.0;
            double depth = 0.2 + _starRng.NextDouble() * 0.55;
            double opacity = 0.22 + _starRng.NextDouble() * 0.28;

            var blob = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = washes[i % washes.Length],
                IsHitTestVisible = false,
                Opacity = opacity,
                Tag = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{bx:F4}|{by:F4}|{size:F1}|{depth:F3}|n")
            };
            Panel.SetZIndex(blob, -25);
            _nebulae.Add(blob);
            _canvas.Children.Add(blob);
        }
    }

    private void BuildStarfield()
    {
        for (int i = 0; i < StarCount; i++)
        {
            double bx = _starRng.NextDouble();
            double by = _starRng.NextDouble();
            double size = 0.55 + _starRng.NextDouble() * 2.2;
            double depth = 0.30 + _starRng.NextDouble() * 1.0;
            double roll = _starRng.NextDouble();
            bool bright = roll > 0.82;
            bool mid = roll > 0.55;

            Brush fill = bright ? _brushes.StarBright : mid ? _brushes.StarDot : _brushes.StarDim;
            double opacity = bright ? 0.95 : mid ? 0.72 : 0.40;

            var star = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = fill,
                IsHitTestVisible = false,
                Opacity = opacity,
                Tag = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{bx:F4}|{by:F4}|{size:F3}|{depth:F3}")
            };
            Panel.SetZIndex(star, -10);
            _stars.Add(star);
            _canvas.Children.Add(star);
        }
    }

    private void EnsureCapacity(int count)
    {
        while (_auraPool.Count < count)
        {
            var aura = new Ellipse
            {
                StrokeThickness = 0,
                IsHitTestVisible = false
            };
            var core = new Ellipse
            {
                StrokeThickness = 0,
                IsHitTestVisible = false
            };
            _auraPool.Add(aura);
            _corePool.Add(core);
            _canvas.Children.Add(aura);
            _canvas.Children.Add(core);
        }
    }

    private void EnsureTrailCapacity(int count)
    {
        while (_trailPool.Count < count)
        {
            var line = new Line
            {
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(line, 8);
            _trailPool.Add(line);
            _canvas.Children.Add(line);
        }
    }
}
