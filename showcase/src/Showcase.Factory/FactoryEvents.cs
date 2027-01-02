using Rocket.Surgery.LaunchPad.Events;

using Showcase.Factory.Events;

namespace Showcase.Factory;

/// <summary>What the factory tells the other services.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<BoosterCompleted>]
[Sends<PayloadCompleted>]
public static partial class FactoryEvents;
