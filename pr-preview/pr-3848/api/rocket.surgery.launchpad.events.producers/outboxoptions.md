# OutboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1598`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9d65dfa4cd0f794b289c42e0c5d0d8641e2d7525/eventing/src/Events.Producers/OutboxOptions.cs)

How the outboxes of an application are sent.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class OutboxOptions
{
    // ...
}
```

## Constructors

- [OutboxOptions](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/constructors.md#constructor)

## Properties

- [BatchSize](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#batchsize) : `int` `get; set` -- How many events are read from the outbox at a time, 100 by default.
- [LeaseDuration](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#leaseduration) : `TimeSpan` `get; set` -- How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( [IEventSender.MaxSendDuration](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ieventsender/properties.md#maxsendduration)).
- [MaxMeasured](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#maxmeasured) : `int` `get; set` -- How far the events in the outbox are counted, 10,000 by default: an outbox with more says this many. It keeps a long outbox from being read as a whole each time.
- [MaxRetryDelay](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#maxretrydelay) : `TimeSpan` `get; set` -- The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.
- [MeasuringInterval](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#measuringinterval) : `TimeSpan` `get; set` -- How often an instance counts what is in the outbox while something listens to its metrics, 15 seconds by default. A health check that is asked more often gets the same answer again. Without a listener or a health check nothing is counted.
- [PollingInterval](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#pollinginterval) : `TimeSpan` `get; set` -- How often the sending instance looks for new events when it has sent them all, a second by default.
- [RefusedRetention](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#refusedretention) : `TimeSpan?` `get; set` -- How long an event that the broker refused stays in the outbox, 30 days by default. Until then [IRefusedEvents](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/irefusedevents.md) can send it again. Null keeps refused events until the application deletes them.
- [ReportAge](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#reportage) : `TimeSpan` `get; set` -- How long after its publish an event that can't be sent is logged as an error, even before it has failed [OutboxOptions.ReportAttempts](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#reportattempts) times. An hour by default. It counts from the publish for a refused event that is sent again too.
- [ReportAttempts](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#reportattempts) : `int` `get; set` -- After how many failed attempts to send it an event is logged as an error, 20 by default, which takes about eight minutes when the broker can't be reached. It is logged once and stays in the outbox, and is tried again as before.
- [SendInBackground](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#sendinbackground) : `bool` `get; set` -- Whether a background service of this application sends the outboxes, as it does by default. Without it they are only sent when something else calls [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers/ioutboxsender/methods.md#sendallasync-cancellationtoken), such as the timer of an Azure Functions application, or by another application on the same database. An Azure Functions application with LaunchPad's timer for the outbox has no such service, whatever this says.
