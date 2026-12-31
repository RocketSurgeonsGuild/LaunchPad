# SignalRPusher<THub, TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers.SignalR](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.signalr.md)
- Type: [SignalRPusher<THub, TEvent>](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.events.producers.signalr/signalrpusher-2.md)
- Kind: `Properties`
- Members: `1`

Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents attributes. The code LaunchPad's analyzer writes for the host registers it.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/eventing/src/Events.Producers.SignalR/SignalRPusher.cs#L55)

What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

```csharp
public object SignalRPusher<THub, EventHost { get; }
```
