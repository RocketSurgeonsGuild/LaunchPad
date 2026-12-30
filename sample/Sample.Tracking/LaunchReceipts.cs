using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.Tracking;

/// <summary>What the ground stations hear from the other services.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "tracking")]
[Receives<RocketLaunched>]
public static partial class LaunchReceipts;
