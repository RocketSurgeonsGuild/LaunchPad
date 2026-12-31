# ServerSentEventsPusher<TClients, TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers.serversentevents.md)
- Type: [ServerSentEventsPusher<TClients, TEvent>](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.events.producers.serversentevents/serversenteventspusher-2.md)
- Kind: `Properties`
- Members: `1`

Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3830-merge.Sha.1a61fa84154b543f7294911efabca922c99cd524/eventing/src/Events.Producers.ServerSentEvents/ServerSentEventsPusher.cs#L19)

What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

```csharp
public object ServerSentEventsPusher<TClients, EventHost { get; }
```
