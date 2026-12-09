using Osmos.Core.Math;

namespace Osmos.Core.Models;

public enum OrbKind
{
    Player,
    Sun,
    Enemy
}

public enum OrbThreatLevel
{
    Self,
    Sun,
    SmallerPrey,
    LargerHazard
}

/// <summary>
/// Abstract orb entity implementing shared mass-radius conservation and Template Method hooks.
/// </summary>
public abstract class OrbBase
{
    protected OrbBase(int id, Vector2D position, Vector2D velocity, double radius)
    {
        if (radius <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius), "Orb radius must be positive.");
        }

        Id = id;
        Position = position;
        Velocity = velocity;
        Mass = System.Math.PI * radius * radius;
    }

    public int Id { get; }
    public abstract OrbKind Kind { get; }
    public Vector2D Position { get; protected set; }
    public Vector2D Velocity { get; protected set; }
    public double Mass { get; protected set; }
    public double Radius => Mass <= 0.0 ? 0.0 : System.Math.Sqrt(Mass / System.Math.PI);
    public bool IsDestroyed { get; protected set; }

    /// <summary>
    /// Hook overridden by <see cref="SunOrb"/> so the sun remains static under all forces and absorptions.
    /// </summary>
    protected virtual bool CanChangeVelocity => true;

    public void AdvanceKinematics(Vector2D newPosition, Vector2D newVelocity)
    {
        if (IsDestroyed || !CanChangeVelocity)
        {
            return;
        }

        Position = newPosition;
        Velocity = newVelocity;
    }

    /// <summary>
    /// Template Method applying mass growth and exact conservation of momentum when allowed.
    /// </summary>
    public void ApplyAbsorption(double deltaMass, Vector2D incomingVelocity)
    {
        if (IsDestroyed || deltaMass <= 0.0)
        {
            return;
        }

        double newMass = Mass + deltaMass;
        if (CanChangeVelocity)
        {
            Velocity = (Velocity * Mass + incomingVelocity * deltaMass) / newMass;
        }

        Mass = newMass;
    }

    public void ShrinkBy(double deltaMass)
    {
        if (IsDestroyed || deltaMass <= 0.0)
        {
            return;
        }

        Mass = System.Math.Max(0.0, Mass - deltaMass);
        if (Mass <= 0.0)
        {
            MarkDestroyed();
        }
    }

    public void SetRadius(double newRadius)
    {
        if (IsDestroyed)
        {
            return;
        }

        if (newRadius <= 0.0)
        {
            MarkDestroyed();
            return;
        }

        Mass = System.Math.PI * newRadius * newRadius;
    }

    public void MarkDestroyed()
    {
        IsDestroyed = true;
        Mass = 0.0;
    }

    public abstract OrbThreatLevel GetThreatRelativeTo(PlayerOrb? player);
}
