using Rocket.Surgery.LaunchPad.Events;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;

namespace Showcase.LaunchSite;

/// <summary>What the launch site tells the other services.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<LaunchPlanned>]
[Sends<LaunchCancelled>]
[Sends<BoosterReady>]
public static partial class LaunchSiteEvents;

/// <summary>What the launch site hears from the factory and the control room.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-site")]
[Receives<BoosterCompleted>]
[Receives<PayloadCompleted>]
[Receives<RocketLaunched>]
[Receives<RocketLost>]
[Receives<BoosterReturned>]
[Receives<BoosterLost>]
[Receives<PayloadDeployed>]
public static partial class LaunchSiteReceipts;
