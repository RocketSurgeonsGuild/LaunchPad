# SignalRPusher<THub, TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.SignalR](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3551/api/rocket.surgery.launchpad.signalr/signalrpusher-2.md)
- Kind: `Methods`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3551-merge.Sha.3f44bcb278ba5fc08b5c2f15e142aaa007e2d66d/src/SignalR/SignalRPusher.cs#L59-L71)

Pushes an event to the clients that are connected now.

```csharp
public sealed class SignalRPusher<THub, TEvent>
{
    public ValueTask SignalRPusher<THub, PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` (`PublishedEvent<TEvent>`)
  The event, with the ID and time of its publish.
- `cancellationToken` (`CancellationToken`)
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
