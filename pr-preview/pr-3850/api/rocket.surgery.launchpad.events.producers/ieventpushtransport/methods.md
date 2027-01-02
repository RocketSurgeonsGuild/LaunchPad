# IEventPushTransport Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventPushTransport](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventpushtransport.md)
- Kind: `Methods`
- Members: `2`

Pushes the events of one event host to the clients that are connected to it. LaunchPad's analyzer registers one for each event host over a client transport, and [IEventPusher](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventpusher.md) calls it; an application calls that.

<a id="canpush"></a>

## CanPush

- Name: `CanPush`
- Modifiers: `abstract`
- Returns: `bool`

Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.

```csharp
public interface IEventPushTransport
{
    public abstract bool CanPush<TEvent>()
    {
        // ...
    }
}
```

## Returns

`bool` -- Whether [IEventPushTransport.PushAsync(PublishedEvent<TEvent>, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/ieventpushtransport/methods.md#pushasync-publishedevent-tevent-cancellationtoken) takes the event.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Pushes an event to the clients that are connected now.

```csharp
public interface IEventPushTransport
{
    public abstract ValueTask PushAsync<TEvent>(
        PublishedEvent<TEvent> published,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers/publishedevent-1.md))
  The event, with the ID and time of its push.
- `cancellationToken` (`CancellationToken`)
  The token of whoever pushes the event.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
