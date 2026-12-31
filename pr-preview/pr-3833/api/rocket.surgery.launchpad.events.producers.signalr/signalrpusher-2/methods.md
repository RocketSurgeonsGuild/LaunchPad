# SignalRPusher<THub, TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3833/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2.md)
- Kind: `Methods`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3833-merge.Sha.f9f328a32093f2d7541f02a3c89d24434b1da161/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L60-L72)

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
  Cancelled when the push takes too long, and with the publisher's token when the event is pushed at once. After a commit the request's token has no say.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
