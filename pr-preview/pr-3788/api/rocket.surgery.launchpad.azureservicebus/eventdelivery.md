# EventDelivery

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.AzureServiceBus](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus.md)
- Version: `2.0.1-pr.1758`
- Namespace: `Rocket.Surgery.LaunchPad.AzureServiceBus`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/AzureServiceBus/EventDelivery.cs)

One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

public abstract class EventDelivery
{
    // ...
}
```

## Properties

- [Abort](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#abort) : `CancellationToken` `abstract` `get` -- Cancelled when the handlers have to stop, as the application does.
- [EventId](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#eventid) : `string` `get` -- The ID of the event in it, which can be another one than the message's.
- [Lost](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#lost) : `CancellationToken` `abstract` `get` -- Cancelled when the message isn't locked to this instance any more, so its handler stops and there is nothing to settle.
- [MaxDuration](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#maxduration) : `TimeSpan?` `virtual` `get` -- How long the delivery may take in all, the wait before the next one included, or `null` for no limit but the options'.
- [Message](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#message) : `ServiceBusReceivedMessage` `get` -- The message.
- [Stopping](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/properties.md#stopping) : `CancellationToken` `abstract` `get` -- Cancelled when nothing should wait for its next delivery any longer.

## Methods

- [AbandonAsync(Dictionary<string, object>)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/methods.md#abandonasync-dictionary-string-object) : `Task` `abstract` -- Gives the message back, which the broker then delivers again.
- [CompleteAsync](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/methods.md#completeasync) : `Task` `abstract` -- Takes the message off the subscription.
- [DeadLetterAsync(string, string?)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.azureservicebus/eventdelivery/methods.md#deadletterasync-string-string) : `Task` `abstract` -- Moves the message to the dead-letter queue.
