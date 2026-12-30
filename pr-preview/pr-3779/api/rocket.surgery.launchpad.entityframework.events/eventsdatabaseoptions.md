# EventsDatabaseOptions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.entityframework.events.md)
- Version: `2.0.1-pr.1707`
- Namespace: `Rocket.Surgery.LaunchPad.EntityFramework.Events`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/eventing/src/EntityFramework.Events/EventsDatabaseOptions.cs)

How the outbox and the inbox treat the database of a DbContext.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

public sealed class EventsDatabaseOptions
{
    // ...
}
```

## Constructors

- [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.entityframework.events/eventsdatabaseoptions/constructors.md#constructor)

## Properties

- [CheckIsolation](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.entityframework.events/eventsdatabaseoptions/properties.md#checkisolation) : `bool` `get; set` -- Whether to check, when the application starts, that a query of the database neither sees what another transaction has not committed yet nor waits for it; true by default. The check writes a row to the table of the outbox's lease in a transaction that it rolls back. The outbox sends events before they are committed on a database that shows them, and stops the application's writers on one that waits, so turn it off only for a database that is known to do neither and can't be checked so.
- [CheckTables](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.entityframework.events/eventsdatabaseoptions/properties.md#checktables) : `bool` `get; set` -- Whether the application refuses to start with two contexts whose outboxes have tables of the same name in one database, by the names of its server and itself; true by default. They would share a lease, and the events of one of them would never be sent. Turn it off only where the connection decides about the schema, as PostgreSQL's `Search Path` does, and the tables are different ones.
