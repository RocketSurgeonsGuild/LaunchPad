# ServerSentEventsPusher<TClients> Methods

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients>](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-1.md)
- Kind: `Methods`
- Members: `2`

Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.

<a id="canpush"></a>

## CanPush

- Name: `CanPush`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L18)

Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.

```csharp
public sealed class ServerSentEventsPusher<TClients>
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
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L22)

Pushes an event to the clients that are connected now.

```csharp
public sealed class ServerSentEventsPusher<TClients>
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
