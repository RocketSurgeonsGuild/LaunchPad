# OutboxBacklog Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxBacklog](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.events.producers/outboxbacklog.md)
- Kind: `Properties`
- Members: `3`

What is in an outbox at one moment.

<a id="oldest"></a>

## Oldest

- Name: `Oldest`
- Modifiers: `nullable` `get; init`
- Returns: `DateTime?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/eventing/src/Events.Producers/OutboxBacklog.cs)

When the event was published that is first in line, in UTC, or null when none waits.

```csharp
public DateTime? Oldest { get; init; }
```

<a id="refused"></a>

## Refused

- Name: `Refused`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/eventing/src/Events.Producers/OutboxBacklog.cs)

How many messages the broker refused. They are not among those that wait.

```csharp
public int Refused { get; init; }
```

<a id="waiting"></a>

## Waiting

- Name: `Waiting`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3813-merge.Sha.9500b5be94483447be0c3e099c603250ae20ee0f/eventing/src/Events.Producers/OutboxBacklog.cs)

How many messages wait to be sent.

```csharp
public int Waiting { get; init; }
```
