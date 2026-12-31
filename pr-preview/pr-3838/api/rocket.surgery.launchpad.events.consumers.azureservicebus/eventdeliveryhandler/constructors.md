# EventDeliveryHandler Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Type: [EventDeliveryHandler](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdeliveryhandler.md)
- Kind: `Constructors`
- Members: `1`

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

<a id="constructor"></a>
<a id="constructor-ioptions-azureservicebusoptions-timeprovider-ilogger-eventdeliveryhandler"></a>

## EventDeliveryHandler(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)

- Name: `Constructor(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/eventing/src/Events.Consumers.AzureServiceBus/EventDeliveryHandler.cs#L24)

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

```csharp
public sealed class EventDeliveryHandler
{
    public EventDeliveryHandler(
        IOptions<AzureServiceBusOptions> options,
        TimeProvider timeProvider,
        ILogger<EventDeliveryHandler> logger)
    {
        // ...
    }
}
```

## Parameters

- `options` (`IOptions<AzureServiceBusOptions>`)
  How long a handler may take, and how long a retry waits.
- `timeProvider` (`TimeProvider`)
  The clock.
- `logger` (`ILogger<EventDeliveryHandler>`)
  The logger.

## Remarks

Azure Service Bus has no delay between two deliveries, and an application may not schedule a copy for one subscription alone. So a message that is to be delivered again stays locked to this instance until the delay is over, and is given back then. An instance that is killed loses the lock, and the broker delivers the message again when it ends.
