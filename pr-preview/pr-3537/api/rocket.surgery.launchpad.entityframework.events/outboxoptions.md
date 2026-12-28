# OutboxOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1463`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3537-merge.Sha.12d4759fea9fc204b51e4bc86d614f1fb1b47239/src/EntityFramework.Events/OutboxOptions.cs)

How the outbox is sent.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public sealed class OutboxOptions
{
    // ...
}
```

## Constructors

- [OutboxOptions](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions/constructors.md#constructor)

## Properties

- [BatchSize](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions/properties.md#batchsize) : `int` `get; set` -- How many events are read from the outbox at a time, 100 by default.
- [LeaseDuration](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions/properties.md#leaseduration) : `TimeSpan` `get; set` -- How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for that. It has to be longer than a transport may take for one send ( `IEventSender.MaxSendDuration`).
- [MaxRetryDelay](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions/properties.md#maxretrydelay) : `TimeSpan` `get; set` -- The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts with a second and doubles the wait each time. Nothing is ever given up because of it.
- [PollingInterval](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.entityframework.events/outboxoptions/properties.md#pollinginterval) : `TimeSpan` `get; set` -- How often the sending instance looks for new events when it has sent them all, a second by default.
