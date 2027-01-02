# EventsDatabaseOptions Properties

- Package: [Rocket.Surgery.LaunchPad.Events.EntityFramework](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.entityframework.md)
- Type: [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.events.entityframework/eventsdatabaseoptions.md)
- Kind: `Properties`
- Members: `2`

How the outbox and the inbox treat the database of a DbContext.

<a id="checkisolation"></a>

## CheckIsolation

- Name: `CheckIsolation`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.EntityFramework/EventsDatabaseOptions.cs)

Whether to check, when the application starts, that a query of the database neither sees what another transaction has not committed yet nor waits for it; true by default. The check writes a row to a table of the outbox or the inbox in a transaction that it rolls back. The outbox sends events before they are committed on a database that shows them, and stops the application's writers on one that waits, so turn it off only for a database that is known to do neither and can't be checked so.

```csharp
public bool CheckIsolation { get; set; }
```

<a id="checktables"></a>

## CheckTables

- Name: `CheckTables`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/eventing/src/Events.EntityFramework/EventsDatabaseOptions.cs)

Whether the application refuses to start with two contexts whose outboxes have tables of the same name in one database, by the names of its server and itself; true by default. They would share a lease, and the events of one of them would never be sent. Turn it off only where the connection decides about the schema, as PostgreSQL's `Search Path` does, and the tables are different ones.

```csharp
public bool CheckTables { get; set; }
```
