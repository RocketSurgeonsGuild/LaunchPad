# IEventPusher<TEvent> Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events.producers.md)
- Type: [IEventPusher<TEvent>](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events.producers/ieventpusher-1.md)
- Kind: `Properties`
- Members: `1`

Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over a client transport lists; an application publishes with [IEventPublisher](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.events.producers/ieventpublisher.md) instead.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `virtual` `get`
- Returns: `object`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3818-merge.Sha.e92107d22bc8fb6a88a2999e2f08307e3cbc9db0/eventing/src/Events.Producers/IEventPusher.cs#L31)

What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so pushers that are made anew for each scope have to name one that isn't.

```csharp
public virtual object EventHost { get; }
```
