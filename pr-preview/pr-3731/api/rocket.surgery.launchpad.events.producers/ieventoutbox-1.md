# IEventOutbox<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1769`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.bc57f6394bed56f2b26d79a03565b3d03ef24997/eventing/src/Events.Producers/IEventOutbox.cs)

Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers one for each event an event host over a broker lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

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

- [AddAsync(PublishedEvent<TEvent>, EventCommit?, CancellationToken)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.producers/ieventoutbox-1/methods.md#addasync-publishedevent-tevent-eventcommit-cancellationtoken) : `ValueTask` `abstract` -- Adds an event to the changes the application is about to save.
