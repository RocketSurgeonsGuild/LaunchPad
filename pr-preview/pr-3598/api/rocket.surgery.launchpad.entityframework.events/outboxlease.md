# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1497`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3598-merge.Sha.512e44032b8165765d659f493b31062c0778fac4/src/EntityFramework.Events/OutboxLease.cs)

The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public sealed class OutboxLease
{
    // ...
}
```

## Constructors

- [OutboxLease](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#expiresat) : `DateTimeOffset` `get; init` -- When the lease ends unless its holder renews it, by the database's clock.
- [Holder](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/pr-preview/pr-3598/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
