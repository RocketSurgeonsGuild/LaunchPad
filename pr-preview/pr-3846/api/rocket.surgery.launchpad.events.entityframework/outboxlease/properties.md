# OutboxLease Properties

- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.events.entityframework.md)
- Type: [OutboxLease](/LaunchPad/pr-preview/pr-3846/api/rocket.surgery.launchpad.events.entityframework/outboxlease.md)
- Kind: `Properties`
- Members: `3`

The one row that says which instance of the application sends the outbox, and until when. The sender inserts it when it is missing: a row seeded by the model would be in every migration.

<a id="expiresat"></a>

## ExpiresAt

- Name: `ExpiresAt`
- Modifiers: `get; init`
- Returns: `DateTime`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/eventing/src/Events.EntityFramework/OutboxLease.cs)

When the lease ends unless its holder renews it, in UTC, by the database's clock.

```csharp
public DateTime ExpiresAt { get; init; }
```

<a id="holder"></a>

## Holder

- Name: `Holder`
- Modifiers: `get; init`
- Returns: `Guid`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/eventing/src/Events.EntityFramework/OutboxLease.cs)

The instance that holds the lease. Every sender has an ID of its own, which it makes when it starts.

```csharp
public Guid Holder { get; init; }
```

<a id="id"></a>

## Id

- Name: `Id`
- Modifiers: `get; init`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3846-merge.Sha.906542b2df2a8c222f2bd6b7a65fd8c6bdbb213e/eventing/src/Events.EntityFramework/OutboxLease.cs)

The row's key.

```csharp
public int Id { get; init; }
```
