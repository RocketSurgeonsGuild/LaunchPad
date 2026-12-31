# EventsDatabaseOptions Properties

- Package: [Rocket.Surgery.LaunchPad.EntityFramework.Events](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.entityframework.events.md)
- Type: [EventsDatabaseOptions](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.entityframework.events/eventsdatabaseoptions.md)
- Kind: `Properties`
- Members: `2`

How the outbox and the inbox treat the database of a DbContext.

<a id="checkisolation"></a>

## CheckIsolation

- Name: `CheckIsolation`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/EntityFramework.Events/EventsDatabaseOptions.cs)

Whether to check, when the application starts, that a query of the database neither sees what another transaction has not committed yet nor waits for it; true by default. The check writes a row to the table of the outbox's lease in a transaction that it rolls back. The outbox sends events before they are committed on a database that shows them, and stops the application's writers on one that waits, so turn it off only for a database that is known to do neither and can't be checked so.

```csharp
public bool CheckIsolation { get; set; }
```

<a id="checktables"></a>

## CheckTables

- Name: `CheckTables`
- Modifiers: `get; set`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/eventing/src/EntityFramework.Events/EventsDatabaseOptions.cs)

Whether the application refuses to start with two contexts whose outboxes have tables of the same name in one database, by the names of its server and itself; true by default. They would share a lease, and the events of one of them would never be sent. Turn it off only where the connection decides about the schema, as PostgreSQL's `Search Path` does, and the tables are different ones.

```csharp
public bool CheckTables { get; set; }
```
