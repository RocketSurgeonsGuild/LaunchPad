# OutboxBacklog Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Properties`
- Members: `3`

What is in an outbox at one moment.

<a id="oldest"></a>

## Oldest

- Name: `Oldest`
- Modifiers: `nullable` `get; init`
- Returns: `DateTimeOffset?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Producers/OutboxBacklog.cs)

When the event was published that is first in line, in UTC, or null when none waits.

```csharp
public DateTimeOffset? Oldest { get; init; }
```

<a id="refused"></a>

## Refused

- Name: `Refused`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Producers/OutboxBacklog.cs)

How many messages the broker refused. They are not among those that wait.

```csharp
public int Refused { get; init; }
```

<a id="waiting"></a>

## Waiting

- Name: `Waiting`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/eventing/src/Events.Producers/OutboxBacklog.cs)

How many messages wait to be sent.

```csharp
public int Waiting { get; init; }
```
