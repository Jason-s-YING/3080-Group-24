using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Patterns;

public sealed class DefaultOrbFactory : IOrbFactory
{
    private int _nextId;

    public void ResetIds() => _nextId = 0;

    public SunOrb CreateSun(Vector2D position, double radius) =>
        new(++_nextId, position, radius);

    public PlayerOrb CreatePlayer(Vector2D position, Vector2D velocity, double radius) =>
        new(++_nextId, position, velocity, radius);

    public EnemyOrb CreateEnemy(Vector2D position, Vector2D velocity, double radius) =>
        new(++_nextId, position, velocity, radius);
}
