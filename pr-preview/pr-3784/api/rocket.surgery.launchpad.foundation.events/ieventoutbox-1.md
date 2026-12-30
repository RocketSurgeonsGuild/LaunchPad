# IEventOutbox<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1659`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/eventing/src/Foundation.Events/IEventOutbox.cs)

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventOutbox<TEvent>
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.

## Remarks

It is called before anything is committed. An event whose changes are rolled back, or never saved, is never sent.

An event can be listed by hosts that push it to connected clients too. They wait for the same commit, and only the outbox knows when that is, so it has to say so.

## Methods

- [AddAsync(PublishedEvent<TEvent>, EventCommit?, CancellationToken)](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.events/ieventoutbox-1/methods.md#addasync-publishedevent-tevent-eventcommit-cancellationtoken) : `ValueTask` `abstract` -- Adds an event to the changes the application is about to save.
