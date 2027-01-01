# EventDeliveryHandler Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventDeliveryHandler](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdeliveryhandler.md)
- Kind: `Methods`
- Members: `1`

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

<a id="handleasync"></a>
<a id="handleasync-eventsubscription-ieventreceiver-eventdelivery"></a>

## HandleAsync(EventSubscription, IEventReceiver, EventDelivery)

- Name: `HandleAsync(EventSubscription, IEventReceiver, EventDelivery)`
- Returns: `Task`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3844-merge.Sha.45f41ca22bfff6c9e0ba48e6f102f93ef49436c0/eventing/src/Events.Consumers.AzureServiceBus/EventDeliveryHandler.cs#L44-L49)

Handles one delivery. It never throws for a handler that failed or a message that could not be settled: the event is delivered again.

```csharp
public sealed class EventDeliveryHandler
{
    public Task HandleAsync(
        EventSubscription subscription,
        IEventReceiver receiver,
        EventDelivery delivery)
    {
        // ...
    }
}
```

## Parameters

- `subscription` ([EventSubscription](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventsubscription.md))
  What the message was received from.
- `receiver` (`IEventReceiver`)
  What handles the event.
- `delivery` ([EventDelivery](/LaunchPad/pr-preview/pr-3844/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery.md))
  The delivery.

## Returns

`Task` -- A task that completes when the message is settled, or can't be any more.
