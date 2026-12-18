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
/// Pooled absorb glitter — WPF-only cosmetic burst when mass transfers.
/// Detects radius growth / disappeared prey from snapshot deltas (no Core physics changes).
/// </summary>
public sealed class AbsorbGlitterFx
{
    private const int MaxParticles = 96;
    private const int BurstCount = 14;
    private const double LifetimeSeconds = 0.55;
    private const double MinRadiusDelta = 0.08;

    private readonly Canvas _canvas;
    private readonly OrbBrushFlyweight _brushes;
    private readonly List<Particle> _particles = new(MaxParticles);
    private readonly List<Ellipse> _pool = new(MaxParticles);
    private readonly Dictionary<int, TrackedOrb> _prev = new();
    private readonly Random _rng = new(4242);

    public AbsorbGlitterFx(Canvas canvas, OrbBrushFlyweight brushes)
    {
        _canvas = canvas;
        _brushes = brushes;

        for (int i = 0; i < MaxParticles; i++)
        {
            var ellipse = new Ellipse
            {
                Width = 3,
                Height = 3,
                Fill = _brushes.GlitterHot,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };
            Panel.SetZIndex(ellipse, 45);
            _pool.Add(ellipse);
            _canvas.Children.Add(ellipse);
        }
    }

    /// <summary>
    /// Compare against previous frame; spawn glitter when an orb vanishes near a growing absorber
    /// or when the player radius ticks up from continuous absorption.
    /// </summary>
    public void Observe(GameSnapshot snapshot, Camera2D camera)
    {
        PlayerOrb? player = snapshot.Player;
        double playerRadius = player is { IsDestroyed: false } ? player.Radius : 0.0;
        Vector2D playerPos = player?.Position ?? Vector2D.Zero;
        bool playerGrew = false;

        if (player is { IsDestroyed: false } &&
            _prev.TryGetValue(player.Id, out TrackedOrb prevPlayer) &&
            player.Radius > prevPlayer.Radius + MinRadiusDelta)
        {
            playerGrew = true;
        }

        var currentIds = new HashSet<int>(snapshot.Orbs.Count);
        foreach (OrbBase orb in snapshot.Orbs)
        {
            currentIds.Add(orb.Id);
        }

        bool spawnedFromGone = false;
        foreach (KeyValuePair<int, TrackedOrb> kv in _prev)
        {
            if (currentIds.Contains(kv.Key))
            {
                continue;
            }

            TrackedOrb gone = kv.Value;
            if (gone.Kind == OrbKind.Sun)
            {
                continue;
            }

            bool nearPlayer = playerGrew &&
                              player is { IsDestroyed: false } &&
                              (gone.Position - playerPos).Length <= playerRadius + gone.Radius + 40.0;

            Vector2D burstAt = gone.Position;
            bool anyAbsorberGrew = false;

            if (!nearPlayer)
            {
                foreach (OrbBase orb in snapshot.Orbs)
                {
                    if (!_prev.TryGetValue(orb.Id, out TrackedOrb before))
                    {
                        continue;
                    }

                    if (orb.Radius <= before.Radius + MinRadiusDelta * 0.5)
                    {
                        continue;
                    }

                    if ((gone.Position - orb.Position).Length <= orb.Radius + gone.Radius + 48.0)
                    {
                        anyAbsorberGrew = true;
                        burstAt = Lerp(gone.Position, orb.Position, 0.35);
                        break;
                    }
                }
            }

            if (nearPlayer || anyAbsorberGrew || playerGrew)
            {
                Vector2D pos = nearPlayer ? Lerp(gone.Position, playerPos, 0.4) : burstAt;
                SpawnBurst(pos, gone.Radius, nearPlayer || playerGrew, camera);
                spawnedFromGone = true;
            }
        }

        // Continuous partial absorb: player grew but prey still alive — sprinkle at player rim.
        if (playerGrew && !spawnedFromGone && player is { IsDestroyed: false })
        {
            SpawnBurst(player.Position, System.Math.Max(2.0, player.Radius * 0.15), true, camera);
        }

        // Refresh tracking for next frame.
        _prev.Clear();
        foreach (OrbBase orb in snapshot.Orbs)
        {
            _prev[orb.Id] = new TrackedOrb(orb.Position, orb.Radius, orb.Kind);
        }
    }

    public void Update(double dt)
    {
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
            e.Fill = p.Brush;
            e.Opacity = p.PeakOpacity * t;
            double size = p.Size * (0.4 + 0.85 * t);
            e.Width = size;
            e.Height = size;
            Canvas.SetLeft(e, p.X - size * 0.5);
            Canvas.SetTop(e, p.Y - size * 0.5);
        }

        for (int i = n; i < _pool.Count; i++)
        {
            _pool[i].Visibility = Visibility.Collapsed;
        }
    }

    private void SpawnBurst(Vector2D worldPos, double massHint, bool playerSide, Camera2D camera)
    {
        var screen = camera.WorldToScreen(worldPos);
        int count = BurstCount + (int)System.Math.Clamp(massHint * 0.15, 0.0, 10.0);
        for (int i = 0; i < count; i++)
        {
            if (_particles.Count >= MaxParticles)
            {
                _particles.RemoveAt(0);
            }

            double angle = _rng.NextDouble() * System.Math.PI * 2.0;
            double speed = 40.0 + _rng.NextDouble() * 160.0;
            double size = 1.6 + _rng.NextDouble() * 3.8;
            double peak = 0.55 + _rng.NextDouble() * 0.4;
            Brush brush = playerSide
                ? (_rng.NextDouble() > 0.45 ? _brushes.GlitterHot : _brushes.GlitterCool)
                : (_rng.NextDouble() > 0.5 ? _brushes.GlitterWarm : _brushes.GlitterHot);

            _particles.Add(new Particle(
                screen.X,
                screen.Y,
                System.Math.Cos(angle) * speed,
                -System.Math.Sin(angle) * speed,
                size,
                LifetimeSeconds * (0.55 + _rng.NextDouble() * 0.55),
                peak,
                brush));
        }
    }

    private static Vector2D Lerp(Vector2D a, Vector2D b, double t) =>
        new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

    private readonly struct TrackedOrb
    {
        public readonly Vector2D Position;
        public readonly double Radius;
        public readonly OrbKind Kind;

        public TrackedOrb(Vector2D position, double radius, OrbKind kind)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
        }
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
        public Brush Brush;

        public Particle(double x, double y, double vx, double vy, double size, double life, double peakOpacity, Brush brush)
        {
            X = x;
            Y = y;
            Vx = vx;
            Vy = vy;
            Size = size;
            Life = life;
            PeakOpacity = peakOpacity;
            Brush = brush;
        }
    }
}
