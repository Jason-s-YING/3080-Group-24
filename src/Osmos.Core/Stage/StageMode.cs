namespace Osmos.Core.Stage;

/// <summary>
/// Playable stage variants: deterministic course layout vs procedural Random.
/// </summary>
public enum StageMode
{
    /// <summary>Force Reception 1 — Seed=3080, 38 enemies (US-01).</summary>
    F1O = 0,

    /// <summary>Procedural Big arena (R=4000, 150–180 enemies) with a fresh seed each start/restart.</summary>
    Random = 1
}
