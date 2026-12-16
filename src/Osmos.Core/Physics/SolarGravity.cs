using Osmos.Core.Math;

namespace Osmos.Core.Physics;

/// <summary>
/// Unidirectional solar gravity helpers: central acceleration and circular-orbit initial velocity.
/// </summary>
public static class SolarGravity
{
    /// <summary>
    /// Acceleration at <paramref name="position"/> under constant gravitational parameter μ:
    /// a(p) = -μ / max(d, ε)^3 * p.
    /// </summary>
    public static Vector2D AccelerationAt(Vector2D position, double mu, double softeningRadius)
    {
        double distance = position.Length;
        double effectiveDistance = System.Math.Max(distance, softeningRadius);
        double scale = -mu / (effectiveDistance * effectiveDistance * effectiveDistance);
        return position * scale;
    }

    /// <summary>
    /// Counter-clockwise circular-orbit velocity: v0 = sqrt(μ / R), tangent = (-y, x) / R.
    /// </summary>
    public static Vector2D CircularOrbitVelocity(Vector2D position, double mu)
    {
        double radius = position.Length;
        if (radius < 1e-12)
        {
            return Vector2D.Zero;
        }

        double speed = System.Math.Sqrt(mu / radius);
        Vector2D tangent = new Vector2D(-position.Y, position.X) / radius;
        return tangent * speed;
    }
}
