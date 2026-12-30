# OutboxLease

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-beta.670`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/EntityFramework.Events/OutboxLease.cs)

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

- [OutboxLease](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxlease/constructors.md#constructor)

## Properties

- [ExpiresAt](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#expiresat) : `DateTime` `get; init` -- When the lease ends unless its holder renews it, in UTC, by the database's clock.
- [Holder](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#holder) : `Guid` `get; init` -- The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.
- [Id](/LaunchPad/api/rocket.surgery.launchpad.entityframework.events/outboxlease/properties.md#id) : `int` `get; init` -- The row's key.
