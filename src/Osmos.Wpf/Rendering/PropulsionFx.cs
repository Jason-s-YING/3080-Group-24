using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Osmos.Core.Camera;
using Osmos.Core.Math;

namespace Osmos.Wpf.Rendering;

/// <summary>
/// Lightweight WPF-only eject flash/trail — visual feedback only; does not affect Core physics.
/// Beefier trailer-style plume (pooled, capped).
/// </summary>
public sealed class PropulsionFx
{
    private const int MaxParticles = 110;
    private const double LifetimeSeconds = 0.85;

    private readonly Canvas _canvas;
    private readonly List<Particle> _particles = new(MaxParticles);
    private readonly List<Ellipse> _pool = new(MaxParticles);
    private readonly Ellipse _flash;
    private readonly Ellipse _flashOuter;
    private readonly Random _rng = new(3080);
    private readonly Brush _particleBrush;
    private readonly Brush _particleHot;
    private readonly Brush _flashBrush;
    private readonly Brush _flashOuterBrush;
    private double _flashLife;

    public PropulsionFx(Canvas canvas)
    {
        _canvas = canvas;
        var fill = new SolidColorBrush(Color.FromRgb(0xC8, 0xF0, 0xFF));
        fill.Freeze();
        _particleBrush = fill;

        var hot = new SolidColorBrush(Color.FromRgb(0xFF, 0xE8, 0xC0));
        hot.Freeze();
        _particleHot = hot;

        var flash = new RadialGradientBrush(
            Color.FromArgb(0xC0, 0xC0, 0xF0, 0xFF),
            Color.FromArgb(0x00, 0x40, 0x80, 0xC0));
        flash.Freeze();
        _flashBrush = flash;

        var flashOuter = new RadialGradientBrush(
            Color.FromArgb(0x70, 0x80, 0xC8, 0xFF),
            Color.FromArgb(0x00, 0x20, 0x40, 0x80));
        flashOuter.Freeze();
        _flashOuterBrush = flashOuter;

        _flashOuter = new Ellipse
        {
            Width = 56,
            Height = 56,
            Fill = _flashOuterBrush,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            Opacity = 0.0
        };
        Panel.SetZIndex(_flashOuter, 38);
        _canvas.Children.Add(_flashOuter);

        _flash = new Ellipse
        {
            Width = 40,
            Height = 40,
            Fill = _flashBrush,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            Opacity = 0.0
        };
        Panel.SetZIndex(_flash, 39);
        _canvas.Children.Add(_flash);

        for (int i = 0; i < MaxParticles; i++)
        {
            var ellipse = new Ellipse
            {
                Width = 3,
                Height = 3,
                Fill = _particleBrush,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(ellipse, 40);
            _pool.Add(ellipse);
            _canvas.Children.Add(ellipse);
        }
    }

    /// <summary>
    /// Spawn a short burst opposite the aim direction (matter ejects away from travel).
    /// </summary>
    public void Burst(Vector2D playerWorld, Vector2D aimWorld, Camera2D camera)
    {
        Vector2D delta = aimWorld - playerWorld;
        double len = delta.Length;
        if (len < 1e-6)
        {
            return;
        }

        Vector2D ejectDir = delta * (1.0 / len);
        var originScreen = camera.WorldToScreen(playerWorld + ejectDir * 10.0);

        _flashLife = 0.28;
        _flash.Visibility = Visibility.Visible;
        _flashOuter.Visibility = Visibility.Visible;
        _flash.Width = 44;
        _flash.Height = 44;
        _flashOuter.Width = 70;
        _flashOuter.Height = 70;
        Canvas.SetLeft(_flash, originScreen.X - 22.0);
        Canvas.SetTop(_flash, originScreen.Y - 22.0);
        Canvas.SetLeft(_flashOuter, originScreen.X - 35.0);
        Canvas.SetTop(_flashOuter, originScreen.Y - 35.0);

        int count = 28;
        for (int i = 0; i < count; i++)
        {
            if (_particles.Count >= MaxParticles)
            {
                _particles.RemoveAt(0);
            }

            double spread = (_rng.NextDouble() - 0.5) * 1.35;
            double px = ejectDir.X * System.Math.Cos(spread) - ejectDir.Y * System.Math.Sin(spread);
            double py = ejectDir.X * System.Math.Sin(spread) + ejectDir.Y * System.Math.Cos(spread);
            double speed = 70.0 + _rng.NextDouble() * 190.0;
            double size = 2.2 + _rng.NextDouble() * 5.6;
            double peakOpacity = 0.70 + _rng.NextDouble() * 0.30;
            bool hot = _rng.NextDouble() > 0.62;

            _particles.Add(new Particle(
                originScreen.X,
                originScreen.Y,
                px * speed,
                -py * speed, // screen Y is flipped vs world
                size,
                LifetimeSeconds * (0.55 + _rng.NextDouble() * 0.55),
                peakOpacity,
                hot));
        }
    }

    public void Update(double dt, Camera2D camera)
    {
        if (_flashLife > 0.0)
        {
            _flashLife -= dt;
            double t = System.Math.Clamp(_flashLife / 0.28, 0.0, 1.0);
            _flash.Opacity = 0.95 * t;
            _flashOuter.Opacity = 0.55 * t;
            double grow = 44.0 + (1.0 - t) * 34.0;
            double growOuter = 70.0 + (1.0 - t) * 48.0;
            double cx = Canvas.GetLeft(_flash) + _flash.Width * 0.5;
            double cy = Canvas.GetTop(_flash) + _flash.Height * 0.5;
            _flash.Width = grow;
            _flash.Height = grow;
            Canvas.SetLeft(_flash, cx - grow * 0.5);
            Canvas.SetTop(_flash, cy - grow * 0.5);
            _flashOuter.Width = growOuter;
            _flashOuter.Height = growOuter;
            Canvas.SetLeft(_flashOuter, cx - growOuter * 0.5);
            Canvas.SetTop(_flashOuter, cy - growOuter * 0.5);
            if (_flashLife <= 0.0)
            {
                _flash.Visibility = Visibility.Collapsed;
                _flashOuter.Visibility = Visibility.Collapsed;
                _flash.Opacity = 0.0;
                _flashOuter.Opacity = 0.0;
            }
        }

        // Particles are screen-space bursts; keep them simple (no world reproject).
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0.0)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Vx *= 0.88;
            p.Vy *= 0.88;
            _particles[i] = p;
        }

        int n = System.Math.Min(_particles.Count, _pool.Count);
        for (int i = 0; i < n; i++)
        {
            Particle p = _particles[i];
            Ellipse e = _pool[i];
            double t = System.Math.Clamp(p.Life / LifetimeSeconds, 0.0, 1.0);
            e.Visibility = Visibility.Visible;
            e.Fill = p.Hot ? _particleHot : _particleBrush;
            e.Opacity = p.PeakOpacity * t;
            e.Width = p.Size * (0.5 + 0.85 * t);
            e.Height = e.Width;
            Canvas.SetLeft(e, p.X - e.Width * 0.5);
            Canvas.SetTop(e, p.Y - e.Height * 0.5);
        }

        for (int i = n; i < _pool.Count; i++)
        {
            _pool[i].Visibility = Visibility.Collapsed;
        }

        _ = camera;
    }

    private struct Particle
    {
        public double X;
        public double Y;
        public double Vx;
        public double Vy;
        public double Size;
        public double Life;
        public double PeakOpacity;
        public bool Hot;

        public Particle(double x, double y, double vx, double vy, double size, double life, double peakOpacity, bool hot)
        {
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
            Size = size;
            Life = life;
            PeakOpacity = peakOpacity;
            Hot = hot;
        }
    }
}
