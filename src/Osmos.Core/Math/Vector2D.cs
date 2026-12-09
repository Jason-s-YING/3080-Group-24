namespace Osmos.Core.Math;

/// <summary>
/// Immutable double-precision 2D Cartesian vector in world or screen space.
/// </summary>
public readonly record struct Vector2D(double X, double Y)
{
    public static Vector2D Zero => new(0.0, 0.0);

    public double LengthSquared => X * X + Y * Y;

    public double Length => System.Math.Sqrt(LengthSquared);

    public Vector2D Normalized()
    {
        double len = Length;
        return len > 1e-12 ? new Vector2D(X / len, Y / len) : Zero;
    }

    public static double Dot(Vector2D a, Vector2D b) => a.X * b.X + a.Y * b.Y;

    public static double Distance(Vector2D a, Vector2D b) => (a - b).Length;

    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);

    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);

    public static Vector2D operator -(Vector2D v) => new(-v.X, -v.Y);

    public static Vector2D operator *(Vector2D v, double scalar) => new(v.X * scalar, v.Y * scalar);

    public static Vector2D operator *(double scalar, Vector2D v) => new(v.X * scalar, v.Y * scalar);

    public static Vector2D operator /(Vector2D v, double scalar) => new(v.X / scalar, v.Y / scalar);
}
