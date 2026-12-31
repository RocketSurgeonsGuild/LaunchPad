# IOutboxSender

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1715`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3756-merge.Sha.64b670a876bf3f9324aeb5b0ae80c9534bccc3fd/eventing/src/Foundation.Events/IOutboxSender.cs)

Sends the committed events of one outbox to their brokers, wherever the outbox is kept. An application has one for each of its outboxes: ask for an `Generic.IEnumerable`1` of it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IOutboxSender
{
    // ...
}
```

## Remarks

A background service calls [IOutboxSender.SendBatchAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendbatchasync-cancellationtoken) for as long as the application runs, unless [OutboxOptions.SendInBackground](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/outboxoptions/properties.md#sendinbackground) is off. Whatever runs now and then, such as a timer, calls [IOutboxSender.SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendallasync-cancellationtoken). Both can run at the same time, in one application or in several: the one that holds the outbox's lease sends.

An event is sent at least once: whoever dies after it sent an event and before it deleted the message leaves it to the next one, which sends it again with the same ID.

## Properties

- [Outbox](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/properties.md#outbox) : `string` `abstract` `get` -- The outbox's name, for logs: with Entity Framework Core, the type of the DbContext.

## Methods

- [ReleaseAsync](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#releaseasync) : `Task` `abstract` -- Gives the lease up, so that another sender doesn't wait for it to end. When that fails it is logged.
- [SendAllAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendallasync-cancellationtoken) : `Task` `abstract` -- Sends every event that waits, and gives the lease up. It does nothing when another sender has the lease.
- [SendBatchAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#sendbatchasync-cancellationtoken) : `Task<TimeSpan>` `abstract` -- Sends the next events, if this sender has the outbox's lease or can get it, and keeps the lease.
- [VerifyAsync(CancellationToken)](/LaunchPad/pr-preview/pr-3756/api/rocket.surgery.launchpad.foundation.events/ioutboxsender/methods.md#verifyasync-cancellationtoken) : `Task` `abstract` -- Checks the settings of the outbox and of what it sends with. The application does it when it starts, whoever sends.
