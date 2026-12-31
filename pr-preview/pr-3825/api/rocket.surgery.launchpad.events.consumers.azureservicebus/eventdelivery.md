# EventDelivery

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/eventing/src/Events.Consumers.AzureServiceBus/EventDelivery.cs)

One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

public abstract class EventDelivery
{
    // ...
}
```

## Properties

- [Abort](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#abort) : `CancellationToken` `abstract` `get` -- Cancelled when the handlers have to stop, as the application does.
- [EventId](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#eventid) : `string` `get` -- The ID of the event in it, which can be another one than the message's.
- [Lost](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#lost) : `CancellationToken` `abstract` `get` -- Cancelled when the message isn't locked to this instance any more, so its handler stops and there is nothing to settle.
- [MaxDuration](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#maxduration) : `TimeSpan?` `virtual` `get` -- How long the delivery may take in all, the wait before the next one included, or `null` for no limit but the options'.
- [Message](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#message) : `ServiceBusReceivedMessage` `get` -- The message.
- [Stopping](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/properties.md#stopping) : `CancellationToken` `abstract` `get` -- Cancelled when nothing should wait for its next delivery any longer.

## Methods

- [AbandonAsync(Dictionary<string, object>)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/methods.md#abandonasync-dictionary-string-object) : `Task` `abstract` -- Gives the message back, which the broker then delivers again.
- [CompleteAsync](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/methods.md#completeasync) : `Task` `abstract` -- Takes the message off the subscription.
- [DeadLetterAsync(string, string?)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.events.consumers.azureservicebus/eventdelivery/methods.md#deadletterasync-string-string) : `Task` `abstract` -- Moves the message to the dead-letter queue.
