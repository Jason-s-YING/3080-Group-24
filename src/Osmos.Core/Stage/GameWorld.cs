using Osmos.Core.Models;

namespace Osmos.Core.Stage;

/// <summary>
/// Mutable simulation world holding the active orb population for stage F1O.
/// </summary>
public sealed class GameWorld
{
    private readonly List<OrbBase> _orbs = new();

    public UniverseConfig Config { get; }

    public PlayerOrb? Player { get; private set; }

    public SunOrb? Sun { get; private set; }

    public IReadOnlyList<OrbBase> Orbs => _orbs;

    public GameWorld(UniverseConfig config)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public void Reset(IEnumerable<OrbBase> orbs)
    {
        ArgumentNullException.ThrowIfNull(orbs);
        _orbs.Clear();
        Player = null;
        Sun = null;

        foreach (OrbBase orb in orbs)
        {
            AddOrb(orb);
        }
    }

    public void AddOrb(OrbBase orb)
    {
        ArgumentNullException.ThrowIfNull(orb);
        _orbs.Add(orb);

        if (orb is PlayerOrb player)
        {
            Player = player;
        }
        else if (orb is SunOrb sun)
        {
            Sun = sun;
        }
    }

    public int PruneDestroyed()
    {
        int removed = 0;
        for (int i = _orbs.Count - 1; i >= 0; i--)
        {
            if (!_orbs[i].IsDestroyed)
            {
                continue;
            }

            if (ReferenceEquals(_orbs[i], Player))
            {
                Player = null;
            }

            _orbs.RemoveAt(i);
            removed++;
        }

        return removed;
    }

    public IReadOnlyList<OrbBase> ActiveOrbsSnapshot() => _orbs.Where(o => !o.IsDestroyed).ToList();
}
