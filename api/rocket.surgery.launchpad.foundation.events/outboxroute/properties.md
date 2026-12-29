# OutboxRoute Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRoute](/LaunchPad/api/rocket.surgery.launchpad.foundation.events/outboxroute.md)
- Kind: `Properties`
- Members: `2`

Which event of which event host a message is.

<a id="eventhost"></a>

## EventHost

- Name: `EventHost`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.e7e0a803f8bfe06e2dc43399df208d3f7128a586/src/Foundation.Events/OutboxRoute.cs)

The full name of the event host.

```csharp
public string EventHost { get; init; }
```

<a id="eventname"></a>

## EventName

- Name: `EventName`
- Modifiers: `get; init`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.e7e0a803f8bfe06e2dc43399df208d3f7128a586/src/Foundation.Events/OutboxRoute.cs)

The event's name on the wire.

```csharp
public string EventName { get; init; }
```
