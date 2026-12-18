using Osmos.Core.Camera;
using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Tests.Camera;

/// <summary>
/// lec9_testing: T-14 Black-Box (Boundary Value), T-15 Integration / UX — Camera2D.
/// </summary>
[TestFixture]
public sealed class Camera2DTests
{
    private UniverseConfig _config = null!;
    private Camera2D _camera = null!;

    [SetUp]
    public void SetUp()
    {
        _config = UniverseConfig.Default;
        _camera = new Camera2D(_config);
        _camera.SetViewport(1280.0, 720.0);
    }

    [Test]
    public void T14_Camera2D_ZoomClampAndBijection()
    {
        // Boundary: many zoom-in notches clamp at MaxZoom.
        _camera.SetZoom(_config.DefaultZoom);
        _camera.ApplyWheelNotches(100);
        Assert.That(_camera.Zoom, Is.EqualTo(_config.MaxZoom).Within(1e-12));

        // Boundary: many zoom-out notches clamp at MinZoom.
        _camera.ApplyWheelNotches(-100);
        Assert.That(_camera.Zoom, Is.EqualTo(_config.MinZoom).Within(1e-12));

        // Default and mid zoom preserve ScreenToWorld(WorldToScreen(p)) bijection.
        double[] zooms = [_config.MinZoom, _config.DefaultZoom, 1.0, 2.0, _config.MaxZoom];
        Vector2D[] points =
        [
            Vector2D.Zero,
            new Vector2D(420.0, 0.0),
            new Vector2D(-300.0, 500.0),
            new Vector2D(999.0, -999.0),
            new Vector2D(12.5, -87.25)
        ];

        foreach (double z in zooms)
        {
            _camera.SetZoom(z);
            _camera.UpdateFocus(new Vector2D(420.0, 0.0));

            foreach (Vector2D p in points)
            {
                Vector2D screen = _camera.WorldToScreen(p);
                Vector2D roundTrip = _camera.ScreenToWorld(screen);
                Assert.That((roundTrip - p).Length, Is.LessThan(1e-9),
                    $"Bijection failed at z={z}, p=({p.X},{p.Y})");
            }
        }
    }

    [Test]
    public void T15_HighZoom_PlayerFocusTracking()
    {
        var player = new Vector2D(420.0, 80.0);

        // At z ≤ z0 = 0.45, camera stays at (0,0).
        _camera.SetZoom(_config.DefaultZoom);
        _camera.UpdateFocus(player);
        Assert.That(_camera.Center.X, Is.EqualTo(0.0).Within(1e-12));
        Assert.That(_camera.Center.Y, Is.EqualTo(0.0).Within(1e-12));

        _camera.SetZoom(0.40);
        _camera.UpdateFocus(player);
        Assert.That(_camera.Center, Is.EqualTo(Vector2D.Zero));

        // At z = 2.0, focus weight is 1 → center within 1.0 wu of player.
        _camera.SetZoom(2.0);
        _camera.UpdateFocus(player);
        Assert.That((_camera.Center - player).Length, Is.LessThan(1.0));

        // Bijection still holds while tracking.
        Vector2D screen = _camera.WorldToScreen(player);
        Vector2D back = _camera.ScreenToWorld(screen);
        Assert.That((back - player).Length, Is.LessThan(1e-9));
    }

    [Test]
    public void WheelStep_MultipliesByConfiguredFactor()
    {
        _camera.SetZoom(1.0);
        _camera.ApplyWheelNotches(1);
        Assert.That(_camera.Zoom, Is.EqualTo(_config.ZoomStepFactor).Within(1e-12));

        _camera.ApplyWheelNotches(-1);
        Assert.That(_camera.Zoom, Is.EqualTo(1.0).Within(1e-12));
    }
}
