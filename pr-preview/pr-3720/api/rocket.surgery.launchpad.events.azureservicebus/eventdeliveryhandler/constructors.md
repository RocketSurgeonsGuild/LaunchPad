# EventDeliveryHandler Constructors

- Package: [Rocket.Surgery.LaunchPad.Events.AzureServiceBus](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.azureservicebus.md)
- Type: [EventDeliveryHandler](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.azureservicebus/eventdeliveryhandler.md)
- Kind: `Constructors`
- Members: `1`

Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.

<a id="constructor"></a>
<a id="constructor-ioptions-azureservicebusoptions-timeprovider-ilogger-eventdeliveryhandler"></a>

## EventDeliveryHandler(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)

- Name: `Constructor(IOptions<AzureServiceBusOptions>, TimeProvider, ILogger<EventDeliveryHandler>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events.AzureServiceBus/EventDeliveryHandler.cs#L22)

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
