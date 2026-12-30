# OutboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-beta.683`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/eventing/src/Foundation.Events/OutboxOptions.cs)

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

- [OutboxOptions](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/constructors.md#constructor)

## Properties

- [BatchSize](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#batchsize) : `int` `get; set` -- How many events are read from the outbox at a time, 100 by default.
- [LeaseDuration](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#leaseduration) : `TimeSpan` `get; set` -- How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( [IEventSender.MaxSendDuration](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ieventsender/properties.md#maxsendduration)).
- [MaxRetryDelay](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#maxretrydelay) : `TimeSpan` `get; set` -- The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.
- [PollingInterval](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#pollinginterval) : `TimeSpan` `get; set` -- How often the sending instance looks for new events when it has sent them all, a second by default.
- [SendInBackground](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#sendinbackground) : `bool` `get; set` -- Whether a background service of this application sends the outboxes, as it does by default. Without it they are only sent when something else calls [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendallasync-cancellationtoken), such as the timer of an Azure Functions application, or by another application on the same database.
