# AzureServiceBusEventSender

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-beta.740`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.73b978e73763910df8e134e95e0b6687facf7872/eventing/src/Events.Producers.AzureServiceBus/AzureServiceBusEventSender.cs)
- Implements: `IEventSender`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

public sealed class AzureServiceBusEventSender
    : Rocket.Surgery.LaunchPad.Events.IEventSender
{
    // ...
}
```

## Properties

- [MaxSendDuration](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/properties.md#maxsendduration) : `TimeSpan` `get` -- The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [Create(IServiceProvider, string)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/methods.md#create-iserviceprovider-string) : [AzureServiceBusEventSender](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md) `static` -- Makes the sender of a topic, which [TopicServiceCollectionExtensions.AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/topicservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) registered.
- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` -- Sends as many of the events as one request to the broker can hold, from the first one on.
