# IEventPusher<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events.md)
- Version: `2.0.1-pr.1481`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3552-merge.Sha.937cd0d828b6f765016a96b8afe8fe4963f8720d/src/Foundation.Events/IEventPusher.cs)

Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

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

It is called when nothing can be rolled back any more. It must not wait for a client, and a push can be lost: a client that is not connected, or that can't keep up, does not get the event.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3552/api/rocket.surgery.launchpad.foundation.events/ieventpusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Pushes an event to the clients that are connected now.
