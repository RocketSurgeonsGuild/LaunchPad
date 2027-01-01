# SignalRPusher<THub> Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalRPusher<THub>](/LaunchPad/pr-preview/pr-3847/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-1.md)
- Kind: `Methods`
- Members: `2`

Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="canpush"></a>

## CanPush

- Name: `CanPush`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L42)

Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.

```csharp
public sealed class SignalRPusher<THub>
{
    public bool CanPush<TEvent>()
    {
        // ...
    }
}
```

## Returns

`bool` -- Whether `IEventPushTransport.PushAsync` takes the event.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3847-merge.Sha.02d4fbb473cfa7b1f418a913236ffea3eac03479/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L48-L60)

Pushes an event to the clients that are connected now.

```csharp
public sealed class SignalRPusher<THub>
{
    public ValueTask PushAsync<TEvent>(
        PublishedEvent<TEvent> published,
        CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` (`PublishedEvent<TEvent>`)
  The event, with the ID and time of its push.
- `cancellationToken` (`CancellationToken`)
  The token of whoever pushes the event.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
