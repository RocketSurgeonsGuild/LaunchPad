# OutboxRoute Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3829/api/rocket.surgery.launchpad.events.producers/outboxroute.md)
- Kind: `Properties`
- Members: `2`

Which event of which event host a message is.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers/OutboxRoute.cs)

The full name of the event host.

```csharp
public string EventHost { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3829-merge.Sha.f73e5d27b74a2036b619083055f8870589bb5550/eventing/src/Events.Producers/OutboxRoute.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```
