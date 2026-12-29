# IEventPusher<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1462`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3571-merge.Sha.6a4353e04eab6c3d4821c55ee588d8a04d8069aa/src/Foundation.Events/IEventPusher.cs)

Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public interface IEventPusher<TEvent>
    where TEvent : notnull
{
    // ...
}
```

## Type Parameters

- `TEvent` -- The event's type.

## Remarks

It is called when nothing can be rolled back any more: at once when the event is published outside any transaction, and after the commit otherwise. The scope that published the event can have ended by then, so a pusher is best a singleton.

It must not wait for a client, and a push can be lost: a client that is not connected, or that can't keep up, does not get the event, and neither does anyone when the process dies right after the commit.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3571/api/rocket.surgery.launchpad.foundation.events/ieventpusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Pushes an event to the clients that are connected now.
