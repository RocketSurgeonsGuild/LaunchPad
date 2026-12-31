# OutboxHealthOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers.md)
- Version: `2.0.1-pr.1551`
- Namespace: `Rocket.Surgery.LaunchPad.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3822-merge.Sha.e1b0382b3c2a949a595a9651377586c9d44e6118/eventing/src/Events.Producers/OutboxHealthOptions.cs)

When the health check of an outbox reports that it falls behind.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events;

public sealed class OutboxHealthOptions
{
    // ...
}
```

## Constructors

- [OutboxHealthOptions](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/outboxhealthoptions/constructors.md#constructor)

## Properties

- [FailureStatus](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/outboxhealthoptions/properties.md#failurestatus) : `HealthStatus` `get; set` -- What the check answers for an outbox that falls behind or can't be read, `HealthStatus.Degraded` by default: it doesn't help an outbox that waits for its broker to take the application out of rotation.
- [MaxAge](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/outboxhealthoptions/properties.md#maxage) : `TimeSpan` `get; set` -- How long the event that is first in line may wait, five minutes by default. An application whose outbox is sent on a timer needs more than the time between two runs.
- [MaxWaiting](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/outboxhealthoptions/properties.md#maxwaiting) : `int?` `get; set` -- How many events may wait, or null, the default, for any number. The outbox is counted that far then, even where that is further than [OutboxOptions.MaxMeasured](/LaunchPad/pr-preview/pr-3822/api/rocket.surgery.launchpad.events.producers/outboxoptions/properties.md#maxmeasured).
