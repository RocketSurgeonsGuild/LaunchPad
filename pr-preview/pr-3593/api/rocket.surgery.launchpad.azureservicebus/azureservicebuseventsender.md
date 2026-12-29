# AzureServiceBusEventSender

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1473`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3593-merge.Sha.389bfd6749ab42da7beeed942d985478900b4dd6/src/AzureServiceBus/AzureServiceBusEventSender.cs)
- Implements: `IEventSender`

Sends one event of an event host to its topic. The code LaunchPad's analyzer writes for the host makes one for each event.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public sealed class AzureServiceBusEventSender
    : Rocket.Surgery.LaunchPad.Events.IEventSender
{
    // ...
}
```

## Properties

- [MaxSendDuration](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender/properties.md#maxsendduration) : `TimeSpan` `get` -- The longest one call of `IEventSender.SendAsync` can take, whatever the broker does. An outbox only sends while it is sure to be the one that sends for at least this long.

## Methods

- [Create(IServiceProvider, string)](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender/methods.md#create-iserviceprovider-string) : [AzureServiceBusEventSender](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender.md) `static` -- Makes the sender of a topic, which [AzureServiceBusServiceCollectionExtensions.AddAzureServiceBusTopic(IServiceCollection, string)](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus/azureservicebusservicecollectionextensions/methods.md#addazureservicebustopic-iservicecollection-string) registered.
- [SendAsync(IReadOnlyList<OutgoingEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.azureservicebus/azureservicebuseventsender/methods.md#sendasync-ireadonlylist-outgoingevent-cancellationtoken) : `ValueTask<int>` -- Sends as many of the events as one request to the broker can hold, from the first one on.
