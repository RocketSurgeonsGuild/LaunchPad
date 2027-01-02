using Rocket.Surgery.LaunchPad.Events;

namespace Showcase.LaunchSite.Events;

/// <summary>The launch site has planned a launch, or changed the plan of one.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="Mission">The name of the mission.</param>
/// <param name="Pad">The pad it leaves from.</param>
/// <param name="PlannedFor">When it is to leave.</param>
/// <param name="Revision">Counts the changes of the plan, from 1. A plan with a lower revision than one already seen is out of date.</param>
[Event(Name = "launch-site.launch-planned")]
public partial record LaunchPlanned(LaunchId LaunchId, string Mission, string Pad, DateTimeOffset PlannedFor, int Revision);

/// <summary>The launch site has cancelled a launch.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="Reason">Why.</param>
/// <param name="CancelledAt">When.</param>
[Event(Name = "launch-site.launch-cancelled")]
public partial record LaunchCancelled(LaunchId LaunchId, string Reason, DateTimeOffset CancelledAt);

/// <summary>A booster stands on the pad with its payload mounted: the launch can go.</summary>
/// <param name="LaunchId">The launch.</param>
/// <param name="BoosterId">The booster.</param>
/// <param name="BoosterSerialNumber">The serial number on its hull.</param>
/// <param name="PayloadId">The payload on top of it.</param>
/// <param name="PayloadName">What the payload is called.</param>
/// <param name="ReadyAt">When the rocket was ready.</param>
[Event(Name = "launch-site.booster-ready")]
public partial record BoosterReady(LaunchId LaunchId, BoosterId BoosterId, string BoosterSerialNumber, PayloadId PayloadId, string PayloadName, DateTimeOffset ReadyAt);
