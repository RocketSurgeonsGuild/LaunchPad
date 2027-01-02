using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;

using Showcase.ControlRoom.Events;
using Showcase.ControlRoom.Received;

namespace Showcase.ControlRoom;

/// <summary>What the control room tells the other services, through its outbox.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<RocketLaunched>]
[Sends<RocketLost>]
[Sends<BoosterReturned>]
[Sends<BoosterLost>]
[Sends<PayloadDeployed>]
public static partial class ControlRoomEvents;

/// <summary>What the control room hears from the factory and the launch site, through its inbox.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "control-room")]
[Receives<BoosterCompleted>]
[Receives<PayloadCompleted>]
[Receives<LaunchPlanned>]
[Receives<LaunchCancelled>]
[Receives<BoosterReady>]
public static partial class ControlRoomReceipts;

/// <summary>
///     Where the rockets are, over server-sent events: GET /events/telemetry-stream. Who may connect is an access rule, as on a request.
/// </summary>
[RequireScope(Scopes.Read)]
[EventHost(EventTransport.ServerSentEvents)]
[Sends<RocketPosition>]
public static partial class TelemetryStream;

/// <summary>
///     The same positions over SignalR, and each change of a flight: the hub at /events/telemetry-hub. A client can't call it: it only listens.
/// </summary>
[RequireScope(Scopes.Read)]
[EventHost(EventTransport.SignalR)]
[Sends<RocketPosition>]
[Sends<FlightChanged>]
public static partial class TelemetryHub;
