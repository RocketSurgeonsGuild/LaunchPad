# IEventPusher<TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IEventPusher<TEvent>](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/ieventpusher-1.md)
- Kind: `Methods`
- Members: `1`

Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/ieventpublisher.md) instead.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Pushes an event to the clients that are connected now.

```csharp
public interface IEventPusher<TEvent>
{
    public abstract ValueTask PushAsync(
        PublishedEvent<TEvent> published,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
  The event, with the ID and time of its publish.
- `cancellationToken` (`CancellationToken`)
  The publisher's token when the event is pushed at once. After a commit it is one that is cancelled when the push takes too long, and never the request's.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
