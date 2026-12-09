using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Patterns;

/// <summary>
/// Abstract Factory creating the family of orb entities with unique IDs.
/// </summary>
public interface IOrbFactory
{
    void ResetIds();
    SunOrb CreateSun(Vector2D position, double radius);
    PlayerOrb CreatePlayer(Vector2D position, Vector2D velocity, double radius);
    EnemyOrb CreateEnemy(Vector2D position, Vector2D velocity, double radius);
}
