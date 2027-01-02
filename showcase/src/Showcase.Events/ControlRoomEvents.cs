using Rocket.Surgery.LaunchPad.Events;

namespace Showcase.Events;

/// <summary>A rocket has left its pad.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="BoosterId">The booster that carries it.</param>
/// <param name="PayloadId">The payload on top.</param>
/// <param name="LaunchedAt">When it left.</param>
[Event(Name = "control-room.rocket-launched")]
public partial record RocketLaunched(LaunchId LaunchId, BoosterId BoosterId, PayloadId PayloadId, DateTimeOffset LaunchedAt);

/// <summary>A rocket was lost before its payload was deployed. Neither the booster nor the payload comes back.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="Phase">The part of the flight it was lost in.</param>
/// <param name="LostAt">When.</param>
[Event(Name = "control-room.rocket-lost")]
public partial record RocketLost(LaunchId LaunchId, FlightPhase Phase, DateTimeOffset LostAt);

/// <summary>A booster has landed and is back at the launch site.</summary>
/// <param name="LaunchId">The launch it flew.</param>
/// <param name="BoosterId">The booster.</param>
/// <param name="ReturnedAt">When it touched down.</param>
[Event(Name = "control-room.booster-returned")]
public partial record BoosterReturned(LaunchId LaunchId, BoosterId BoosterId, DateTimeOffset ReturnedAt);

/// <summary>A payload is in its orbit.</summary>
/// <param name="LaunchId">The launch that carried it.</param>
/// <param name="PayloadId">The payload.</param>
/// <param name="OrbitKilometers">The height of the orbit.</param>
/// <param name="DeployedAt">When it was released.</param>
[Event(Name = "control-room.payload-deployed")]
public partial record PayloadDeployed(LaunchId LaunchId, PayloadId PayloadId, int OrbitKilometers, DateTimeOffset DeployedAt);

/// <summary>Where a rocket is. The control room pushes it to whoever watches, and keeps none of it.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="Mission">The name of the mission.</param>
/// <param name="Phase">The part of the flight.</param>
/// <param name="Latitude">Degrees north.</param>
/// <param name="Longitude">Degrees east.</param>
/// <param name="AltitudeKilometers">Height above the ground.</param>
/// <param name="VelocityKilometersPerSecond">How fast it is.</param>
/// <param name="At">When it was there.</param>
[Event(Name = "control-room.rocket-position")]
public partial record RocketPosition(
    LaunchId LaunchId,
    string Mission,
    FlightPhase Phase,
    double Latitude,
    double Longitude,
    double AltitudeKilometers,
    double VelocityKilometersPerSecond,
    DateTimeOffset At
);

/// <summary>The parts of a flight.</summary>
public enum FlightPhase
{
    /// <summary>On the pad, engines running.</summary>
    Liftoff,

    /// <summary>The booster burns.</summary>
    Ascent,

    /// <summary>The booster has let go and the upper stage burns.</summary>
    Separation,

    /// <summary>The payload is released.</summary>
    Deployment,

    /// <summary>The booster comes down.</summary>
    Descent,

    /// <summary>The booster stands on the ground again.</summary>
    Landed,
}
