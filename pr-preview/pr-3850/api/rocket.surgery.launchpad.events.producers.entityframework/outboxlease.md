# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/eventing/src/Events.Producers.EntityFramework/OutboxLease.cs)

The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

public sealed class OutboxLease
{
    // ...
}
```

## Constructors

- [OutboxLease](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease/properties.md#expiresat) : `DateTimeOffset` `get; init` -- When the lease ends unless its holder renews it, in UTC, by the database's clock.
- [Holder](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.events.producers.entityframework/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
