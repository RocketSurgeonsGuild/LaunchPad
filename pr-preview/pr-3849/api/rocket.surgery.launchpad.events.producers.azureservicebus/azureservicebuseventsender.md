# AzureServiceBusEventSender

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus.md)
- Version: `2.0.1-pr.1590`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.Producers.AzureServiceBus/AzureServiceBusEventSender.cs)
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

- [MaxSendDuration](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/properties.md#maxsendduration) : `TimeSpan` `get` -- The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [Create(IServiceProvider, string)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/methods.md#create-iserviceprovider-string) : [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender.md) `static` -- Makes the sender of a topic, which [SenderServiceCollectionExtensions.AddAzureServiceBusSender(IServiceCollection)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/senderservicecollectionextensions/methods.md#addazureservicebussender-iservicecollection) registered.
- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.producers.azureservicebus/azureservicebuseventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` -- Sends as many of the events as one request to the broker can hold, from the first one on.
