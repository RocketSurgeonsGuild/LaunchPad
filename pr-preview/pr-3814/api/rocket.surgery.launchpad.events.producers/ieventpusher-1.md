# IEventPusher<TEvent>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3814-merge.Sha.390d318c365bebc7cf08bbc729f77adf6bb117a4/eventing/src/Events.Producers/IEventPusher.cs)

Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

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

It is called when nothing can be rolled back any more: at once when the event is published outside any transaction, and in the background after the commit otherwise. The scope that published the event can have ended by then, so a pusher is best a singleton.

It must not wait for a client, and a push can be lost: a client that is not connected, or that can't keep up, does not get the event, and neither does anyone when the process dies right after the commit. When too many events wait for a slow host, the next are not pushed ( [EventPushOptions.QueueSize](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers/eventpushoptions/properties.md#queuesize)).

It must not publish an event of its own event host and wait for that: such an event waits for the push that publishes it.

## Properties

- [EventHost](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers/ieventpusher-1/properties.md#eventhost) : `object` `virtual` `get` -- What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

## Methods

- [PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3814/api/rocket.surgery.launchpad.events.producers/ieventpusher-1/methods.md#pushasync-publishedevent-tevent-cancellationtoken) : `ValueTask` `abstract` -- Pushes an event to the clients that are connected now.
