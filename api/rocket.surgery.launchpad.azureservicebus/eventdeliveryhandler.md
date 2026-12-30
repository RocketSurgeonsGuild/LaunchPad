# EventDeliveryHandler

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/AzureServiceBus/EventDeliveryHandler.cs)

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public sealed class EventDeliveryHandler
{
    // ...
}
```

## Remarks

Azure Service Bus has no delay between two deliveries, and an application may not schedule a copy for one subscription alone. So a message that is to be delivered again stays locked to this instance until the delay is over, and is given back then. An instance that is killed loses the lock, and the broker delivers the message again when it ends.

## Constructors

- [EventDeliveryHandler(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventdeliveryhandler/constructors.md#constructor-ioptions-azureservicebusoptions-timeprovider-ilogger-eventdeliveryhandler) -- Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

## Methods

- [HandleAsync(EventSubscription, IEventReceiver, EventDelivery)](/LaunchPad/api/rocket.surgery.launchpad.azureservicebus/eventdeliveryhandler/methods.md#handleasync-eventsubscription-ieventreceiver-eventdelivery) : `Task` -- Handles one delivery. It never throws for a handler that failed or a message that could not be settled: the event is delivered again.
