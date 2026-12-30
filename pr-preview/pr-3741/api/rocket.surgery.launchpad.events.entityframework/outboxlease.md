# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.entityframework.md)
- Version: `2.0.1-pr.1784`
- Namespace: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/eventing/src/Events.EntityFramework/OutboxLease.cs)

The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

public sealed class OutboxLease
{
    // ...
}
```

## Constructors

- [OutboxLease](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.entityframework/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#expiresat) : `DateTime` `get; init` -- When the lease ends unless its holder renews it, in UTC, by the database's clock.
- [Holder](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
