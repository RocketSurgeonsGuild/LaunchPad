using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.LaunchControl;

/// <summary>What launch control tells the other services.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<RocketLaunched>]
public static partial class LaunchEvents;
