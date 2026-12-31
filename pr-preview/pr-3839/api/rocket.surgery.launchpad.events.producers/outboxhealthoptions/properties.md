# OutboxHealthOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.producers.md)
- Type: [OutboxHealthOptions](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.producers/outboxhealthoptions.md)
- Kind: `Properties`
- Members: `3`

When the health check of an outbox reports that it falls behind.

<a id="failurestatus"></a>

## FailureStatus

- Name: `FailureStatus`
- Modifiers: `get; set`
- Returns: `HealthStatus`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.6b77d1917ac0d0c07787619dbfbc1a1e39da2d2b/eventing/src/Events.Producers/OutboxHealthOptions.cs)

What the check answers for an outbox that falls behind or can't be read, `HealthStatus.Degraded` by default: it doesn't help an outbox that waits for its broker to take the application out of rotation.

```csharp
public HealthStatus FailureStatus { get; set; }
```

<a id="maxage"></a>

## MaxAge

- Name: `MaxAge`
- Modifiers: `get; set`
- Returns: `TimeSpan`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.6b77d1917ac0d0c07787619dbfbc1a1e39da2d2b/eventing/src/Events.Producers/OutboxHealthOptions.cs)

How long the event that is first in line may wait, five minutes by default. An application whose outbox is sent on a timer needs more than the time between two runs.

```csharp
public TimeSpan MaxAge { get; set; }
```

<a id="maxwaiting"></a>

## MaxWaiting

- Name: `MaxWaiting`
- Modifiers: `nullable` `get; set`
- Returns: `int?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3839-merge.Sha.6b77d1917ac0d0c07787619dbfbc1a1e39da2d2b/eventing/src/Events.Producers/OutboxHealthOptions.cs)

How many events may wait, or null, the default, for any number. The outbox is counted that far then, even where that is further than [OutboxOptions.MaxMeasured](/LaunchPad/pr-preview/pr-3839/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#maxmeasured).

```csharp
public int? MaxWaiting { get; set; }
```
