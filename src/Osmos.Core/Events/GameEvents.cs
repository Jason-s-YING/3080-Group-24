using Osmos.Core.Math;
using Osmos.Core.Models;

namespace Osmos.Core.Events;

public sealed record OrbAbsorbedEvent(int AbsorberId, int AbsorbedId, double TransferredMass);

public sealed record HudUpdatedEvent(
    double PlayerRadius,
    double VictoryRadius,
    double Progress,
    double Zoom,
    string StateName);

public sealed record GameSnapshot(
    IReadOnlyList<OrbBase> Orbs,
    PlayerOrb? Player,
    SunOrb? Sun,
    string StateName,
    double Zoom,
    Vector2D CameraCenter);
