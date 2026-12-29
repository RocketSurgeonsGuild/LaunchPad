# OutboxRoute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3589/api/rocket.surgery.launchpad.foundation.events/outboxroute.md)
- Kind: `Properties`
- Members: `2`

Which event of which event host a message is.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3589-merge.Sha.e1967ed9dbd5f9b52c8e6cfffe99b2cd4b67b867/src/Foundation.Events/OutboxRoute.cs)

The full name of the event host.

```csharp
public string EventHost { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3589-merge.Sha.e1967ed9dbd5f9b52c8e6cfffe99b2cd4b67b867/src/Foundation.Events/OutboxRoute.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```
