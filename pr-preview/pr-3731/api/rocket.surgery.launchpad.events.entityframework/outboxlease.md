# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.entityframework.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/eventing/src/Events.EntityFramework/OutboxLease.cs)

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

- [OutboxLease](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.entityframework/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#expiresat) : `DateTime` `get; init` -- When the lease ends unless its holder renews it, in UTC, by the database's clock.
- [Holder](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
