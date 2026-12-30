# EventDeliveryHandler

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Version: `2.0.1-pr.1774`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.f43dd654e4f8cb3da710f5ba1a03c1cb6fb046f8/eventing/src/Events.Consumers.AzureServiceBus/EventDeliveryHandler.cs)

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

public sealed class EventDeliveryHandler
{
    // ...
}
```

## Remarks

Azure Service Bus has no delay between two deliveries, and an application may not schedule a copy for one subscription alone. So a message that is to be delivered again stays locked to this instance until the delay is over, and is given back then. An instance that is killed loses the lock, and the broker delivers the message again when it ends.

## Constructors

- [EventDeliveryHandler(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdeliveryhandler/constructors.md#constructor-ioptions-azureservicebusoptions-timeprovider-ilogger-eventdeliveryhandler) -- Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

## Methods

- [HandleAsync(EventSubscription, IEventReceiver, EventDelivery)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdeliveryhandler/methods.md#handleasync-eventsubscription-ieventreceiver-eventdelivery) : `Task` -- Handles one delivery. It never throws for a handler that failed or a message that could not be settled: the event is delivered again.
