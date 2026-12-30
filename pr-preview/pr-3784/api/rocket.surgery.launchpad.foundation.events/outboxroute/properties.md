# OutboxRoute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3784/api/rocket.surgery.launchpad.foundation.events/outboxroute.md)
- Kind: `Properties`
- Members: `2`

Which event of which event host a message is.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/eventing/src/Foundation.Events/OutboxRoute.cs)

The full name of the event host.

```csharp
public string EventHost { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3784-merge.Sha.d5362c5a55bdd88df56417c1b69d0d0bdf1e37f1/eventing/src/Foundation.Events/OutboxRoute.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```
