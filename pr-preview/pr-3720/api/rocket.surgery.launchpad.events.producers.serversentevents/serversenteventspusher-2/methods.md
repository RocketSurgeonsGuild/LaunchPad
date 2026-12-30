# ServerSentEventsPusher<TClients, TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3720/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2.md)
- Kind: `Methods`
- Members: `1`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

<a id="pushasync"></a>
<a id="pushasync-publishedevent-tevent-cancellationtoken"></a>

## PushAsync(PublishedEvent<TEvent>, CancellationToken)

- Name: `PushAsync(PublishedEvent<TEvent>, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3720-merge.Sha.41e976c52f494648358101235d91c3e00a9bc2d3/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L19)

Pushes an event to the clients that are connected now.

```csharp
public sealed class ServerSentEventsPusher<TClients, TEvent>
{
    public ValueTask ServerSentEventsPusher<TClients, PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
    {
        // ...
    }
}
```

## Parameters

- `published` (`PublishedEvent<TEvent>`)
  The event, with the ID and time of its publish.
- `cancellationToken` (`CancellationToken`)
  The publisher's token when the event is pushed at once. After a commit it is one that is cancelled when the push takes too long, and never the request's.

## Returns

`ValueTask` -- A task that completes when the event is on its way to every client.
