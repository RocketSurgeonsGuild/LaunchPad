# OutboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1771`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3795-merge.Sha.98cb47ffbc57ffe88706ddbf4ab14dd180fe3c7f/eventing/src/Foundation.Events/OutboxOptions.cs)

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

- [OutboxOptions](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/constructors.md#constructor)

## Properties

- [BatchSize](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#batchsize) : `int` `get; set` -- How many events are read from the outbox at a time, 100 by default.
- [LeaseDuration](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#leaseduration) : `TimeSpan` `get; set` -- How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( [IEventSender.MaxSendDuration](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/ieventsender/properties.md#maxsendduration)).
- [MaxRetryDelay](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#maxretrydelay) : `TimeSpan` `get; set` -- The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.
- [PollingInterval](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#pollinginterval) : `TimeSpan` `get; set` -- How often the sending instance looks for new events when it has sent them all, a second by default.
- [SendInBackground](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#sendinbackground) : `bool` `get; set` -- Whether a background service of this application sends the outboxes, as it does by default. Without it they are only sent when something else calls [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3795/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendallasync-cancellationtoken), such as the timer of an Azure Functions application, or by another application on the same database.
