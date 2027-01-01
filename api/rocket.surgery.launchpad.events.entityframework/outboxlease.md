# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/api/rocket.surgery.launchpad.events.entityframework.md)
- Version: `2.0.1-beta.749`
- Namespace: `Rocket.Surgery.LaunchPad.Events.EntityFramework`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.920067257ee03ea23d62e7319e0ebbb3a8538da1/eventing/src/Events.EntityFramework/OutboxLease.cs)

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

- [OutboxLease](/LaunchPad/api/rocket.surgery.launchpad.events.entityframework/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#expiresat) : `DateTime` `get; init` -- When the lease ends unless its holder renews it, in UTC, by the database's clock.
- [Holder](/LaunchPad/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/api/rocket.surgery.launchpad.events.entityframework/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
