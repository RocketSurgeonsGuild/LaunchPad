---
title: Events
description: An event says something happened. An application lists the events it sends and receives on event hosts. Publishing one sends it as JSON to other services over Azure Service Bus, or to connected clients over server-sent events.
---

An **event** is a message that says something happened, sent to other processes without any of them asking for it. An application lists
the events it sends, and those it [receives](#receiving-events), on an **event host**, a class for one transport, the way an [operation host](../operations/) lists operations.
LaunchPad writes the code that carries them. One publish sends the event over every event host that lists it.

| Transport                                 | For                                      | An event is sent                                                                     |
| ----------------------------------------- | ---------------------------------------- | ------------------------------------------------------------------------------------ |
| [Azure Service Bus](#azure-service-bus)   | other services                           | once the application's changes are committed, and again until the namespace takes it |
| [Server-sent events](#server-sent-events) | the browsers and other clients connected | once the application's changes are committed, to whoever is connected then           |
| [SignalR](#signalr)                       | the browsers and other clients connected | once the application's changes are committed, to whoever is connected then           |

[Events between two services](../../guides/events/) builds a service that publishes and one that receives, step by step.
The reasons behind the design are in
[ADR 0019](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0019-events-are-declared-on-event-hosts.md) and
[ADR 0020](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0020-launchpad-carries-events-itself.md).

## Declaring an event

An event is a plain type of its own: a class, record, struct, union or interface, with no reference to Keryx. Put it in a contracts or core
project and mark it `[Event]`:

```csharp
using Rocket.Surgery.LaunchPad.Events;

[Event]
public record RocketLaunched(Guid RocketId, string Pad);

[Event(Name = "countdown.held")]
public record CountdownHeld(string Reason);
```

- **`[Event]` puts the type in the JSON context manifest** of its library, so the application that references the library has the JSON
  metadata for it (see [JSON and native AOT](../../guides/json-and-native-aot/#the-generated-json-context)). It sends nothing by itself.
- **`Name` is what the event is called on every transport.** It defaults to the type's name, with the names of the types it is nested in
  before it: `Rockets.Retired` is `RocketsRetired`. Renaming the type changes it, so name an event that others depend on.

A Keryx notification is not an event: it stays inside its process.

## Listing events on an event host

```csharp
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

[EventHost(EventTransport.ServerSentEvents, Policy = ["launch-control"])]
[Sends<RocketLaunched>(Audience = ApiAudience.Public, Version = "2")]
[Sends<CountdownHeld>]
public static partial class LaunchEvents;
```

An event leaves the application only through a host that lists it. Nothing is found by scanning: publishing an event no host lists writes a
debug log message and does nothing else.

Each listing has an **audience**, `Internal` by default, and can have a **version**, as an operation does (see
[audiences](../../guides/api-generators/#audiences)). They belong to the listing and not to the event, so one event can be public on one host and
internal on another. They are documentation: they name the [AsyncAPI document](#asyncapi-documents) that describes the event (`internal`,
`public-v2`), and don't decide who receives it. The host's authorization does.

An application may declare as many event hosts as it has groups of clients.

## Publishing

Inject `IEventPublisher`, which the package of any transport brings. A library that publishes and has no event host references
`Rocket.Surgery.LaunchPad.Events.Producers` itself:

```csharp
public static partial class LaunchRocket
{
    public record Request(Guid Id) : IRequest<Response>;

    public record Response(DateTimeOffset LaunchedAt);

    private static async ValueTask<Response> Handle(
        Request request, LaunchContext context, IEventPublisher events, TimeProvider time, CancellationToken cancellationToken)
    {
        context.Launches.Add(new() { RocketId = request.Id });
        await events.PublishAsync(new RocketLaunched(request.Id, "39A"), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return new(time.GetUtcNow());
    }
}
```

- **An event an Azure Service Bus host lists is published before the save**, as above. It is
  [saved with the application's changes](#publishing-with-the-applications-changes), and once they are committed it goes to Service Bus and
  to every host over server-sent events and SignalR that lists it too. When they are rolled back, or never saved, nobody gets it.
- **An event only hosts over server-sent events and SignalR list** [is pushed at once](#when-clients-get-an-event), unless a transaction is
  open. Without one, publish it _after_ the save, and pass no cancellation token: `PublishAsync` stops when the one it has is cancelled, so a
  caller that disconnects between the save and the publish would lose the event for everyone.
- **The type argument decides which hosts get the event**, not the type of the value. A union is listed and published as the union, and
  written as its case: `PublishAsync<MissionOutcome>(new Landed("LZ-1"))`.
- **Publishing doesn't wait for clients or for a broker.** The task completes when every host has queued the event, given it to SignalR's
  [backplane](#several-instances) or added it to its outbox.
- **`PublishAsync` takes `EventPublishOptions`**, which have no settings yet: they are where a later version puts what is said about one event,
  such as a delay, without a change to the interface your code calls and mocks. Leave them out, and name the token:
  `PublishAsync(launched, cancellationToken: cancellationToken)`. Every outbox, and every transport that pushes to clients, gets the object you pass, as
  `PublishedEvent<TEvent>.Options`. What sends an outbox to a broker gets what the outbox kept.
- **The publisher is a scoped service.** A singleton, such as a background service, creates a scope to publish.
- **When a host fails**, for example because no JSON context declares the event, `PublishAsync` throws the failure. The other hosts still get
  the event, except that clients don't get one the outbox could not take. A push that fails after the commit can't be thrown any more, so it
  is [logged](#when-clients-get-an-event).

### When clients get an event

An outbox keeps an event for Azure Service Bus until it is sent. Clients connected over server-sent events and SignalR have none: the instance
that published the event pushes it, once, when nothing can take the event back any more.

| The event is listed                 | and it is published                                     | Clients get it                                 |
| ----------------------------------- | ------------------------------------------------------- | ---------------------------------------------- |
| on an Azure Service Bus host too    | outside a transaction                                   | when the next `SaveChangesAsync` has succeeded |
| on an Azure Service Bus host too    | in a transaction, or saved in one                       | when that transaction is committed             |
| on hosts that push to clients alone | in a transaction of a `DbContext` that has an outbox    | when that transaction is committed             |
| on hosts that push to clients alone | anywhere else, such as in an application with no outbox | at once                                        |

A transaction is one of `Database.BeginTransactionAsync`, or a `TransactionScope`. The `DbContext` is the one of the scope the event is
published in.

- **A push can be lost.** When the process dies right after the commit, clients never get the event, though Service Bus still does. A client
  that needs the current state [reads it after connecting](#what-a-client-can-rely-on).
- **A push that fails doesn't fail the save.** The changes are committed by then, so `SaveChangesAsync` and `CommitAsync` succeed, the
  failure is logged as an error, and the span of that event host is marked as failed. A request that is cancelled after the commit doesn't
  stop the push either.
- **The save or commit doesn't wait for a push.** It puts the event in a queue and returns, so a slow SignalR
  [backplane](#several-instances) keeps no database connection. Each event host has a queue of its own and pushes its events one after the
  other, in the order they were published. A push that takes longer than 10 seconds is given up and logged as an error.
- **A full queue gives the push up**, with a warning that names the event. The commit neither waits nor fails. A commit puts all of its
  events in the queue at once, so set `QueueSize` higher than the most events one commit has. A host that needs 20 milliseconds for a push
  keeps up with 50 events a second.
- **An application that stops** pushes what is still in the queues, for five seconds at most. A warning says how many events it gave up. Its
  own clients are disconnected by then, so this is for those of [other instances](#several-instances).
- **A publish that pushes at once waits for the push**, after what is in the queue of that event host, for 10 seconds at most. After them it
  fails with a `TimeoutException` that names what should have pushed the event, also when only the events before it took that long. The other event
  hosts still get the event. A push that was given up and fails later is logged as an error.
- **A retry pushes once.** When an execution strategy runs a transaction again, only the attempt that commits counts.
- **A commit that PostgreSQL turns into a rollback pushes nothing.** It does that after a statement in the transaction failed, without an
  error. So before a transaction with waiting events is committed, LaunchPad runs a `SELECT 1` in it, which fails in such a transaction.
  [SQL Server](#sql-server) and [SQLite](#sqlite) commit what the other statements did, so clients do get those events.
- **Don't change an event after publishing it**, not even after the commit. Clients get the object as it is when it is pushed, and nothing
  says when that is; Service Bus gets it as it was published.

| `EventPushOptions` | Default   | Meaning                                                                                                          |
| ------------------ | --------- | ---------------------------------------------------------------------------------------------------------------- |
| `QueueSize`        | 1000      | How many events can wait in the queue of one event host                                                          |
| `StopTimeout`      | 5 seconds | How long an application that stops waits for the events in the queues. The host's `ShutdownTimeout` includes it. |

Some cases need care with transactions of your own. Where LaunchPad can't tell whether an event was committed, clients don't get it, and a
warning is logged except where noted:

- **Begin and commit through a `DbContext` with an outbox.** LaunchPad doesn't see what is done on the `DbTransaction` itself, by another
  `DbContext` or in SQL. Give the `DbContext` a transaction of another library with `Database.UseTransactionAsync`, and commit it with
  `Database.CommitTransactionAsync`. Without the first, the save counts as the commit, and clients get an event that can still be rolled
  back. A transaction begun with `Database.BeginTransactionAsync` and committed on its `DbTransaction` pushes nothing, without a warning.
- **A rollback to a savepoint** with `RollbackToSavepointAsync` takes back the events saved since it was made. One on the `DbTransaction` or in
  SQL isn't seen, and clients still get them. An event only push hosts list has no row that says on which side
  of the savepoint it was, so clients don't get those published since the first savepoint that wasn't released.
- **A commit that fails without saying whether it happened**, because the connection was lost, pushes nothing. If it did happen, Service Bus
  still gets the event.
- **Publish in a `TransactionScope` before `Complete()`.** An event only push hosts list goes out at once after it.

## Azure Service Bus

In an ASP.NET Core application, reference Azure's client library and the provider of Entity Framework Core for PostgreSQL, SQL Server or SQLite:

```xml
<PackageReference Include="Azure.Messaging.ServiceBus" Version="7.21.0" />
<!-- or Microsoft.EntityFrameworkCore.SqlServer, or Microsoft.EntityFrameworkCore.Sqlite -->
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
```

For these the [LaunchPad SDK](../integration-packages/#events) adds `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`, which sends, and
`Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`, which has the outbox. A worker, or a library that has the event host, references
`Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` in place of Azure's library, and the SDK adds the outbox. Without the SDK, reference both packages
yourself.

Declare the event host, and say which namespace it sends to:

```csharp
[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(LaunchContext))]
[Sends<RocketLaunched>]
[Sends<CountdownHeld>]
public static partial class LaunchEvents;

services.AddDbContext<LaunchContext>(options => options.UseNpgsql(connectionString));
services.Configure<AzureServiceBusOptions>(options =>
{
    options.FullyQualifiedNamespace = "launches.servicebus.windows.net";
    options.Credential = new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);
});
```

[A Joint](../templates/) registers the rest; an application without Joints calls `services.AddLaunchEvents()`. There is nothing to map.
`DbContext` can be left out when the application has only one. The identity needs the role **Azure Service Bus Data Sender**.

### Publishing with the application's changes

Publishing adds the event to the **outbox**, a table of the host's `DbContext`, and the application's own `SaveChangesAsync` writes it:

```csharp
private static async ValueTask<Response> Handle(Request request, LaunchContext context, IEventPublisher events, CancellationToken cancellationToken)
{
    context.Launches.Add(new() { RocketId = request.Id });
    await events.PublishAsync(new RocketLaunched(request.Id, "39A"), cancellationToken: cancellationToken);
    await context.SaveChangesAsync(cancellationToken);
    return new();
}
```

- **An event is sent if its changes are committed, and never if they aren't**: not when the save fails, and not when a transaction around it
  is rolled back. Publish before you save, on the `DbContext` of the same scope. An event that was published and that no save was tried for
  is logged as a warning when the scope ends. A save that fails throws, so its events aren't logged again: when you catch the exception and
  save something else instead, publish the event again.
- **Every committed event is sent at least once.** An instance that dies between sending an event and deleting its row leaves it to the
  next, which sends it again with the same ID. So does one whose lease ends in between, because the database is very slow. A receiver that
  can't handle an event twice remembers the IDs it has seen, or its topic has duplicate detection on.
- **An event's JSON context is registered with `AddJsonTypeInfoResolver`**, like
  [any context of your own](../../guides/json-and-native-aot/#chaining-a-context-of-your-own). One added to ASP.NET Core's HTTP JSON options
  alone doesn't reach the outbox, and publishing throws. The context LaunchPad writes needs nothing.
- **The order is not promised.** Events are read in the order they were saved, but a transaction that commits late, a retry or a second
  topic changes it.

### The tables and their migration

The registration of an event host over Azure Service Bus adds three tables to the `DbContext`'s model, so the next migration has them:
`LaunchPadOutbox` and `LaunchPadOutboxLease`, and `LaunchPadInbox` for [what it receives](#handled-once). All three are there whether the
application sends, receives or both.

```bash
dotnet ef migrations add AddEvents
```

- **Apply the migration before the application that needs it starts.** An application that already had an outbox gets a migration for
  `LaunchPadInbox`. Until the table is there every event it receives fails, and goes to the dead-letter queue after its last delivery.
- **An application on an earlier preview needs another migration.** `LaunchPadOutbox` has two more columns, `Attempts` and `ReportedAt`, and an
  index of `RefusedAt` and `Sequence`. Without the columns no event can be published or sent. Refused events used to stay for good, and now
  [those older than 30 days are deleted](#refused-events) as soon as the application runs: set `RefusedRetention` to `null` first to keep them.
- **You need no `IDesignTimeDbContextFactory`.** `dotnet ef` takes the `DbContext` from the application, with the tables. If you have one, it
  has to [apply the application's Joints](#a-design-time-factory), or its next migration drops them.
- **Change them in `OnModelCreating`** like any table, for example `modelBuilder.Entity<OutboxMessage>().ToTable("outbox", "events")`. Two
  contexts on the same database, each with an event host, need tables with different names.
- **Query filters don't apply to them.** LaunchPad leaves out the filters of the `DbContext` when it asks its own tables, so one that you give
  every entity, for tenants or for soft deletes, hides no event from it.
- **A row says which event host and event it is for.** Renaming an event host's class, or an event, leaves the rows that weren't sent yet
  behind: they are logged and stay in the table. Send them first, or rename them there with a migration.

#### A design-time factory

Most applications need none. `dotnet ef` builds the application's host, without starting it, and takes the `DbContext` from its services, with
everything the Joints configure: the outbox and the inbox, and the columns of [domain primitives](../domain-primitives/). An
`IDesignTimeDbContextFactory` replaces that with a `DbContext` that has none of it.

Keep a factory where the application doesn't register the `DbContext`, such as in an application of its own for the migrations, or where the
migrations need other options. Make them with a `JointDbContextOptionsBuilder`, which applies the Joints first:

```csharp
using Rocket.Surgery.LaunchPad.EntityFramework;

public sealed class LaunchContextFactory : IDesignTimeDbContextFactory<LaunchContext>
{
    public LaunchContext CreateDbContext(string[] args) =>
        new(new JointDbContextOptionsBuilder<LaunchContext>(args).UseNpgsql("Host=localhost;Database=launches").Options);
}
```

- **What the factory configures wins.** The Joints are applied when the builder is made, so the database is the factory's, even when a Joint
  registers the `DbContext` with another connection or another provider.
- **Nothing starts.** The Joints that configure services run, with the application's configuration and `args` as its command line. What
  `Program.cs` registers itself isn't there.
- **Only an application has it.** It is a [template](../templates/#the-foundation-templates) written into a project on the generic host or
  ASP.NET Core that references Entity Framework Core. A class library can't know the Joints of the applications that use it. A factory there needs
  `modelBuilder.AddLaunchPadEvents()` in the context's `OnModelCreating`; with the event host's registration as well, the tables are still
  added once. If you have a loop there that changes how every `DateTime` is stored, make the call after it, or the migrations have other
  columns than the application expects.

**LPAD5001** warns about a factory without the Joints when they would change its `DbContext`: the outbox and the inbox of an event host, the domain primitives of
its entities, or a Joint of the project that calls `ConfigureDbContext`. It has two fixes:

- **Remove the factory.** Offered only when the application registers the `DbContext` in `Program.cs` or in a Joint of the same project, the
  factory sets nothing the registration doesn't, and nothing else uses it. When the factory names another database, the fix says so:
  `dotnet ef database update` then changes the application's. `dotnet format` never removes a factory.
- **Apply the Joints**, as above.

### The database

The outbox and the inbox use Entity Framework Core alone, so they need a relational database and no particular one. They are tested on
**PostgreSQL**, **[SQL Server](#sql-server)** and **[SQLite](#sqlite)**. The SDK adds the packages beside the providers of these three; beside
another one, reference `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` yourself to send, and
`Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework` to receive.

When the application starts, it checks what they count on: a query must neither see what another transaction has not committed yet, nor wait
for it. It writes a row in a transaction, looks for it from a second connection, and rolls the transaction back. When the database fails this,
the application stops with a message that says what is wrong. When the database can't be reached at that moment, the application starts, logs
a warning that says why, and nothing is sent or received until the check has passed.

That check is all LaunchPad knows of a database it isn't tested on. When it passes with the provider of another database than these three, the
application starts and logs one warning for each `DbContext`, with the provider's name. Try out there what your application counts on, above all that two copies of
an event that arrive at once are handled once. `EventsDatabaseOptions.CheckIsolation = false` turns the check off, for a database that is
known to pass and can't be checked this way, for example because the application may have only one connection.

Once you have tried it out, turn the warning off by its log category. The only other warning in it is that the check could not be done when the application started:

```json title="appsettings.json"
{
    "Logging": {
        "LogLevel": {
            "Rocket.Surgery.LaunchPad.Events.EntityFramework.EventsDatabase": "None"
        }
    }
}
```

It can't tell what a database does when a statement fails. Some end the transaction and tell nobody, as MySQL does for a deadlock. The inbox
notices, and the event is delivered again. In a transaction of your own, let the exception through: if you go on and commit, clients can get an
event that was rolled back.

A few more rules hold on every database:

- **Each `DbContext` with an outbox needs tables of its own.** Two of them in the same tables would share one lease, and only one of them would
  be sent, so the application doesn't start. Give one of them another schema or other table names in its `OnModelCreating`. Where the
  connection string decides about the schema, as PostgreSQL's `Search Path` does, the tables have one name and are different ones: set
  `EventsDatabaseOptions.CheckTables` to `false`.
- **Times are stored as UTC**, in columns that your own conventions for `DateTime` don't change: no converter, column type or precision.

### SQL Server

The outbox and the inbox work on SQL Server and Azure SQL Database, with tables of the same names. The database needs one setting,
**read committed snapshot isolation**. Without it queries wait for every open transaction that wrote to what they read, so the sender would wait
for the application and the application for the sender, and the check above stops the application. Azure SQL Database has it on. On SQL Server a database that Entity Framework Core creates
has it too, and one that was made in another way does not. Turn it on once:

```sql
ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON;
```

The statement waits until nothing else is connected to the database. `WITH ROLLBACK IMMEDIATE` at its end disconnects the others instead, and
their open transactions are lost.

What differs from PostgreSQL:

- **A statement that fails doesn't end the transaction.** A handler that catches the exception can go on, and what its other statements did is
  committed. Some errors do end it, such as a failed conversion, a deadlock, or any error under `SET XACT_ABORT ON`. After one of those the
  inbox refuses everything the handler does with its `DbContext`, and the event is delivered again. Without an inbox, stop and let the exception
  through: the commit or the `TransactionScope` fails, but what is saved after the error can already be committed by itself, events included.
- **A stored procedure that times out can leave its own transaction open** inside yours, unless it sets `XACT_ABORT ON`. SQL Server then reports
  that your transaction is committed, and rolls all of it back when the connection is closed. The inbox notices, and the event is delivered
  again. In a transaction of your own, let the exception through.
- **`SaveChangesAsync` has no savepoint with `MultipleActiveResultSets=True`** in the connection string. Rows it wrote before it failed, an
  event's among them, are then still in the transaction. Roll the transaction back after a save that failed, or leave the setting out.
- **For `IsolationLevel.Snapshot`** in `InboxOptions`, the database also has to allow it: `ALTER DATABASE CURRENT SET ALLOW_SNAPSHOT_ISOLATION ON`.

### SQLite

SQLite is good for one instance with little to write, such as a small application, a tool, or development and tests. It has **one writer at a
time**, and the inbox's transaction is that writer for as long as a handler runs:

- **Every other write waits while a handler runs**: requests that save, the outbox, and the handler of the next event. They wait as long as
  `Default Timeout` in the connection string says, 30 seconds by default, and then fail with _database is locked_. Keep handlers short, and set
  `MaxConcurrentEvents` to 1, as more handlers only wait for each other. Reading
  doesn't wait in WAL mode, which Entity Framework Core turns on in a file it creates; for any other, run `PRAGMA journal_mode = WAL` once.
- **A handler that saves through a second `DbContext` fails**, unless that one uses the inbox's connection and transaction. It waits for the
  handler that waits for it, until the timeout. The event is then delivered again, and fails the same way.
- **All instances have to be on one machine**, as they share the file.
- **Give the `DbContext` a connection string**, not an open connection. With one connection for all, as tests with a database in memory have,
  the outbox would send events before they are committed, so the application doesn't start. Use a file in tests too.
- **Clear the change tracker after a rollback** when you go on with the same `DbContext`: `ChangeTracker.Clear()`. SQLite gives the key of a
  row that was rolled back to the next one, and Entity Framework Core refuses two entities with one key.
- **There is no `TransactionScope`** and no `IsolationLevel.Snapshot`; every transaction is serializable.
- **A statement that fails doesn't end the transaction**, as on SQL Server.

### Who sends

Every instance of the application has a background service for the outbox. One of them sends at a time, the one that holds its **lease**, a
row that says by the database's clock until when it does. It renews the lease while it runs, and gives it up when it stops. An
application that stops finishes the send that is on its way and starts no other: what is left of the batch waits for the next instance. When it is
killed, another one takes over once the lease has ended.

- **A broker that can't be reached costs no event.** The events stay in the table, and are tried again after one second, then two, up to
  `MaxRetryDelay`. The events of other topics go on.
- **An event that keeps failing is logged as an error**, once, when it has failed `ReportAttempts` times or is older than `ReportAge`. The
  entry has its name, its ID, its event host, how often it failed and how old it is, so you can alert on it. The event is never given up: it stays
  first in line, and the later events of its topic wait behind it. Its row counts the `Attempts`, for all instances together.
- **An event the namespace refuses**, because it is larger than the topic takes, is logged as an error and [set aside](#refused-events), so the
  ones behind it are sent.
- **A database that answers too slowly for the lease** costs no event either, but nothing is sent while it lasts. The instance logs a warning,
  gives the lease up so that a faster one can take over, and keeps trying. Raise `LeaseDuration` when that goes on.

| `OutboxOptions`     | Default    | Meaning                                                                                                                                                |
| ------------------- | ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `LeaseDuration`     | 1 minute   | How long an instance is the one that sends after it last said so. It has to be longer than one send may take, or the application stops when it starts. |
| `PollingInterval`   | 1 second   | How often the sending instance looks for new events                                                                                                    |
| `BatchSize`         | 100        | How many events it reads at a time                                                                                                                     |
| `MaxRetryDelay`     | 30 seconds | The longest it waits before it tries again                                                                                                             |
| `ReportAttempts`    | 20         | After how many failed attempts an event is logged as an error. With the other defaults that takes about eight minutes.                                 |
| `ReportAge`         | 1 hour     | How long after its publish an event that can't be sent is logged as an error, even with fewer attempts                                                 |
| `RefusedRetention`  | 30 days    | How long a refused event is kept. Null keeps it until the application deletes it.                                                                      |
| `SendInBackground`  | on         | Whether this application's background service sends. Off, something else has to, such as [Azure Functions](#sending-from-azure-functions).             |
| `MeasuringInterval` | 15 seconds | How often an instance counts what is in the outbox for its [metrics and health check](#metrics-and-health)                                             |
| `MaxMeasured`       | 10,000     | How far it counts                                                                                                                                      |

| `AzureServiceBusOptions`                | Default              | Meaning                                                                                                  |
| --------------------------------------- | -------------------- | -------------------------------------------------------------------------------------------------------- |
| `FullyQualifiedNamespace`, `Credential` |                      | The namespace, and who the application is to it                                                          |
| `ConnectionString`                      |                      | Both in one, for the emulator                                                                            |
| `Source`                                | `/{ApplicationName}` | The CloudEvents `source` of every event                                                                  |
| `SendTimeout`                           | 10 seconds           | How long one send may take. The outbox tries again, not the client, so the client's own retries are off. |
| `CreateTopics`                          | off                  | Creates the topics that don't exist when the application starts                                          |
| `AdministrationConnectionString`        | `ConnectionString`   | What `CreateTopics` uses, where it is another one: the emulator manages its topics on another port       |
| `ConfigureClient`                       |                      | Changes the other options of Azure's client, such as `TransportType`                                     |

#### Refused events

An event the broker refused stays in the outbox with the time and the reason. Trying it again as it is mostly ends the same way, so nothing does
that by itself. Once the cause is gone, such as after the topic was given a larger limit, inject `IRefusedEvents` and send it again:

```csharp
app.MapGet("/outbox/refused", async (IRefusedEvents refused, CancellationToken cancellationToken) =>
    ( await refused.ListAsync(cancellationToken: cancellationToken) )
   .Select(message => new RefusedEvent(message.EventId, message.EventName, message.RefusedAt, message.RefusedReason))
   .ToArray());

app.MapPost("/outbox/refused/{eventId}", async (string eventId, IRefusedEvents refused, CancellationToken cancellationToken) =>
    await refused.ResendAsync(eventId, cancellationToken) ? Results.Accepted() : Results.NotFound());

public sealed record RefusedEvent(string Id, string Name, DateTime? RefusedAt, string? Reason);
```

Protect such endpoints like any other that administers the application, and declare `RefusedEvent[]` in its
[JSON context](../../guides/json-and-native-aot/).

- **It keeps its ID**, so a receiver that got it some other way skips it. `ResendAllAsync` does the same for all of them.
- **`ListAsync` answers a page**, the ones first that were refused first. Pass the last event of a page to get the next one: `await refused.ListAsync(100, page[^1], cancellationToken)`.
- **After 30 days it is deleted**, by whichever instance sends, which logs how many it deleted. `RefusedRetention` changes that.
- **There is one `IRefusedEvents` for each outbox.** An application with two `DbContext`s that have one injects
  `IEnumerable<IRefusedEvents>`, and tells them apart by `Outbox`.

### Sending from Azure Functions

An Azure Functions application can send the outbox on a timer, and delete old events from the [inbox](#handled-once): beside the background services of another application, or in their place where no
application is always running. Reference `Rocket.Surgery.LaunchPad.Events.AzureFunctions` in it, along with the packages and the event hosts
of the application that publishes. The package has the function, `LaunchPadOutbox`; the application only sets its schedule, in the application
setting `LaunchPadOutboxSchedule`:

```json
{
    "Values": {
        "LaunchPadOutboxSchedule": "0 * * * * *"
    }
}
```

- **The setting is required.** Without it, Azure Functions logs an error and disables the function, and the application runs on without sending. It is an
  [NCRONTAB expression](https://learn.microsoft.com/azure/azure-functions/functions-bindings-timer#ncrontab-expressions), here every minute.
- **A run sends everything that waits**, then gives the lease up. While another application holds the lease the run does nothing, so an
  application whose background service sends all the time leaves the function nothing to do. To leave sending to the function alone, set
  `SendInBackground` to `false` in the other applications.
- **The background services are off in the application that has the function**, since Azure Functions may stop it while no function runs. Set
  `OutboxOptions.SendInBackground` and `InboxOptions.CleanInBackground` to `true` to have both, on a plan that is always on.
- **An event waits for the next run** when it can't be sent. The run then ends with a warning that names the events, and
  [an event that keeps failing](#who-sends) is logged as an error. A run fails only when the database can't be reached or used.
- **It deletes [refused events](#refused-events) too** once they are older than `RefusedRetention`.
- **A run that Azure Functions ends**, because it takes longer than the application's `functionTimeout`, loses no event. The lease ends by itself,
  and a later run goes on. When it can still say that it stops, the run ends after the send that is on its way and gives the lease up.

Any other timer can do the same: inject `IEnumerable<IOutboxSender>` and call `SendAllAsync` on each, and
`IEnumerable<IInboxCleaner>` and call `CleanAsync` on each.

### An outbox of your own

The outbox on Entity Framework Core is one implementation of what `Rocket.Surgery.LaunchPad.Events.Producers` describes. Another
database can have one, such as a document database whose documents hold their own events:

- an `IEventOutbox<TEvent>` adds the event, made with `OutboxMessage.Create`, to what the application saves, and keeps the `EventCommit` it
  is given with it. Call its `Committed()` once the changes are committed, for several events in the order they were published, and never when they aren't: that is what
  [pushes the event to clients](#when-clients-get-an-event). It is null when no host does;
- an `IEventTransaction`, registered as a scoped service, is optional. It makes an event no outbox keeps wait for a transaction that is open;
- an `IOutboxStore` reads the committed messages, deletes the sent ones, counts them for the [metrics](#metrics-and-health), and keeps the lease. Its messages can derive from `OutboxMessage`,
  to say which document they are in;
- `services.TryAddOutbox(...)` registers the store and `services.TryAddOutboxRoute(...)` who sends each event.

The lease, the retries and the background service are LaunchPad's for all of them. They take the time from the application's `TimeProvider`, so a
test can move it. An `IOutboxStore` decides by its database's clock when a lease ends, so that no instance's clock matters. The generated event hosts over Azure Service Bus use the
one on Entity Framework Core.

### Topics

Each event goes to **a topic of its own, with the event's name**. The code that deploys the namespace creates the topics, and a subscription
for each service that receives one. An application runs with the right to send and no more.

For local development and tests, `CreateTopics = true` creates the topics that are missing, and the subscriptions the application receives
from, with the namespace's defaults. It needs the role **Azure Service Bus Data Owner**, so leave it off in production.

An event can be sent by one Service Bus host only, since it has one topic (LPAD4033).

### The message

A message is a [CloudEvent](https://cloudevents.io) in binary mode, which any Service Bus client can read:

| Part of the message                                       | Value                                                                          |
| --------------------------------------------------------- | ------------------------------------------------------------------------------ |
| the body                                                  | the event's JSON and nothing else, written with the application's JSON options |
| `MessageId`, `cloudEvents_id`                             | the ID of the publish, the same however often the event is sent                |
| `Subject`, `cloudEvents_type`                             | the event's name                                                               |
| `ContentType`                                             | `application/json`                                                             |
| `cloudEvents_specversion`                                 | `1.0`                                                                          |
| `cloudEvents_source`                                      | which application it is from                                                   |
| `cloudEvents_time`                                        | when it was published, as an AMQP timestamp                                    |
| `cloudEvents_traceparent`, `traceparent`, `Diagnostic-Id` | the [trace](#tracing) it was published in                                      |
| `cloudEvents_tracestate`, `tracestate`                    | the vendors' part of the trace, where there is one                             |

The [AsyncAPI documents](#asyncapi-documents) describe the topics and these properties to the services that read them.

## Receiving events

An application receives events over Azure Service Bus. It lists them on an event host with `[Receives<T>]`, and names the **subscription** it
reads on the topic of each:

```csharp
[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-control", DbContext = typeof(LaunchContext))]
[Receives<PaymentSettled>]
public static partial class PaymentEvents;
```

In an ASP.NET Core application, reference [Keryx](https://github.com/RocketSurgeonsGuild/Keryx) beside [Azure's library](#azure-service-bus), and
the [LaunchPad SDK](../integration-packages/#events) adds `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`, which receives. It brings
`Rocket.Surgery.LaunchPad.Events.Consumers`, for the handlers. Beside a database provider the SDK adds the inbox too,
`Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`. A worker, or a library that has the event host, references the first of them in place
of Azure's library, beside Keryx. Without the SDK, reference the first, the inbox and Keryx yourself. The `DbContext` is the one the handlers save their changes with, whose [inbox](#handled-once) has each event handled once.
It can be left out when the application has only one. The identity needs the role **Azure Service Bus Data Receiver**.

Each event has **one handler**. Declare a request derived from `Received<TEvent>`, with the handler beside it:

```csharp
public static partial class OnPaymentSettled
{
    public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

    private static async ValueTask<Outcome> Handle(Message message, LaunchContext context, CancellationToken cancellationToken)
    {
        var launch = await context.Launches.FindAsync([message.Event.LaunchId], cancellationToken);
        if (launch is null) return new Reject("No such launch");

        launch.IsPaid = true;
        await context.SaveChangesAsync(cancellationToken);
        return new Done();
    }
}
```

- **It is a Keryx request**, so its behaviors run. Each delivery has a service scope of its own. A test
  [delivers an event](../../guides/events/#test-a-handler) without a broker.
- **It states no access rule**, as the broker decided who may send it. [Who the handler is](#who-a-handler-is) says what that means for the
  requests it sends.
- **The request and its handler can be in a library** the application references. LPAD4036 reports a listed event with no request, and its code
  fix writes one. Keryx reports a request with no handler, or with two.
- **`message` has what the sender said about the event**: its `Id`, the same at every delivery, its `Source` and `Time`, and the
  `DeliveryCount`.
- **An interface or abstract event needs `[JsonDerivedType]`s** that say which types it can be. The application doesn't start without them.
- **An event the handler publishes** goes out when the handler's changes are committed, as [anywhere else](#when-clients-get-an-event), and
  not at all when it fails before that. It is in the trace of the event being handled.
- **An event host can both send and receive**, and an event can be on both lists: the application then gets its own.
- **The JSON context LaunchPad writes covers** the events a host receives, as it does those it sends. Register a context of your own with
  `AddJsonTypeInfoResolver`, as for [the outbox](#publishing-with-the-applications-changes): an application that has none for an event stops
  when it starts.

### What a handler answers

| Outcome                    | What becomes of the event                                                                                                                                                                                                           |
| -------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `new Done()`               | It is handled, and leaves the subscription.                                                                                                                                                                                         |
| `new Retry()`              | It is delivered again later. `new Retry(TimeSpan.FromMinutes(1))` says when; `Reason` says why.                                                                                                                                     |
| `new Reject("The reason")` | It goes to the subscription's dead-letter queue at once, with the reason and an optional `Description`.                                                                                                                             |
| an exception               | The same as `Retry()`, with the exception logged and the name of its type kept as the reason, except `NotAuthenticatedException` and `NotAuthorizedException`, which are a `Reject` because the next delivery would be refused too. |

### Handled once

An event can arrive more than once, for example when the application dies between handling it and saying so. The **inbox** skips the repeats:
it records the event in a table of the host's `DbContext`, `LaunchPadInbox`, in the transaction the handler's changes are saved in. Either
both are committed or neither is.

- **Leave the transaction to the inbox.** It begins one before the handler runs and commits it when the handler answers `Done`. The handler
  calls `SaveChangesAsync` as anywhere else. It can't begin, commit or roll back that transaction with Entity Framework Core: that throws. Don't do it with raw SQL or
  the driver either, which nothing can stop. Code that is used elsewhere too can
  look at `context.Database.CurrentTransaction` first. Savepoints are the handler's to use.
- **Save before you answer `Done`.** Changes left unsaved in the `DbContext` fail the delivery, as nothing would ever save them. To leave some
  out, call `ChangeTracker.Clear()`.
- **Only `Done` is recorded.** After `Retry`, `Reject` or an exception everything the handler saved is rolled back, and the next delivery
  runs it again. An event that is sent again from the dead-letter queue is therefore handled.
- **Two copies delivered at once are handled once.** The second waits until the first one's transaction ends, then is skipped, or
  handled if the first one failed. A copy that waits longer than the `DbContext`'s command timeout (30 seconds by default) is delivered again later.
- **An event is told apart by its `Source` and `Id`**, for each subscription by itself: two subscriptions of one application both handle it. A sender without LaunchPad has to give each
  event an `Id` of its own, and a repeat the same one. A message without any is told apart by its place in the subscription, so only its own deliveries are recognized as repeats.
- **What the handler publishes** goes out once, after the inbox's commit.
- **When the connection is lost** while the handler runs, everything it does with the `DbContext` from then on throws, and the event is
  delivered again. Until that handler returns, the next delivery can run beside it.

**What it doesn't cover.** It makes one transaction of one `DbContext` happen once, and nothing else:

- **Effects outside the database**, such as an e-mail or a request to another service. They happen again when the handler runs again. Have the
  handler publish an event and do it there, or pass the event's `Id` along as an [idempotency key](../../guides/api-generators/#idempotency).
- **A second `DbContext`**, unless it uses the same connection and the same transaction (`UseTransactionAsync`). One of another type can still
  save by itself after the connection was lost. What it saves by itself stays
  saved when the inbox rolls back.
- **A transaction of the handler's own** on another connection, for the same reason.
- **Repeats after seven days**, or whatever `Retention` says. Make it longer than an event can wait in the subscription or its dead-letter queue and still be sent again.

**A handler that catches a failed SQL statement** on PostgreSQL can't go on as if nothing happened ([SQL Server](#sql-server) and [SQLite](#sqlite) differ). PostgreSQL gives up the whole transaction with the first
statement that fails, and commits nothing of it. The inbox notices: the event isn't recorded, and the delivery fails with an exception that says
so in the log. A `DbUpdateException` from `SaveChangesAsync` is the exception, as Entity Framework Core goes back to
a savepoint of its own. Around raw SQL, or a query, make one:

```csharp
var transaction = context.Database.CurrentTransaction!;
await transaction.CreateSavepointAsync("pad", cancellationToken);
try
{
    await context.Database.ExecuteSqlAsync($"INSERT INTO pads (name) VALUES ({pad})", cancellationToken);
}
catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
{
    await transaction.RollbackToSavepointAsync("pad", cancellationToken);
}
```

**A behavior of your own that begins a transaction, saves changes or tries again** belongs after the inbox, for example in Keryx's `Transaction` phase,
where it finds the inbox's transaction open. One without a phase runs before it, and has to leave requests that implement `IReceivedEvent` alone:

- A transaction it begins fails the delivery.
- So do changes the handler left for it to save.
- After a failure the inbox doesn't run again in the same scope, whose `DbContext` still tracks what was rolled back. The broker does the retrying.

**Register the `DbContext` as scoped**, as `AddDbContext` does. With a transient one the handler would have another than the inbox, so the application doesn't start.

| `InboxOptions`      | Default        | Meaning                                                                                                                                                                              |
| ------------------- | -------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Retention`         | 7 days         | How long an event is remembered                                                                                                                                                      |
| `IsolationLevel`    | read committed | How isolated the transaction is. In a stricter one the database can refuse a statement or the commit because of another transaction, and the event is delivered again.               |
| `CleanInBackground` | on             | Whether this application's background service deletes the events it no longer has to remember. Off, something else has to, such as [Azure Functions](#sending-from-azure-functions). |
| `CleaningInterval`  | 1 hour         | How often it does                                                                                                                                                                    |

**Turn the inbox off** with `Inbox = false` on the event host. It then needs no `DbContext` to receive, and works under [native AOT](#native-aot). Every handler
has to be safe to run twice for one event, one after the other or at the same time.

An event host without an inbox adds no tables. If no other host of the application uses the `DbContext` for an outbox or an inbox, its model has lost all three, and the next migration
**drops them**, with the events they remember. To keep them, such as for turning the inbox on again, call `modelBuilder.AddLaunchPadEvents()` in `OnModelCreating`.

### Retries

The wait before the next delivery is two seconds, then four, and doubles up to five minutes. A subscription allows ten deliveries unless it
says otherwise, which with these defaults take over thirteen minutes, so a shorter outage costs no event. After the last one Azure Service
Bus moves the event to the dead-letter queue itself. Why the last delivery failed is in the message's `launchpad_retryReason` property:
the reason the handler gave, or the name of the exception's type. The exception's text is only in the log, as it can hold what not everybody who
reads the queue may see.

- **An event that waits stays locked to the instance**, because Azure Service Bus has no delay of its own, and the instance renews the lock
  until the wait is over.
- **The instance goes on with other events** while up to `MaxWaitingEvents` wait, 100 for each subscription by default. When that many wait, one
  more counts towards `MaxConcurrentEvents` until its delay is over. An instance whose handlers all fail therefore stops taking events once
  `MaxWaitingEvents` and `MaxConcurrentEvents` of them wait, rather than failing all of them. Set `MaxWaitingEvents` lower to stop sooner in an
  outage, or higher when a few events of many fail for long. Every event that waits is in the instance's memory.
- **`CountWaitingEvents` stops sooner still**: every event that waits then counts towards `MaxConcurrentEvents`.
- **`MaxRetryDelay` is the longest delay**, also for one the handler asks for. For a longer wait, save the work and answer `Done`.
- **The last delivery waits too**, before Azure Service Bus gets it back and moves it to the dead-letter queue.
- **When the application stops**, it takes no new events, gives back those that wait at once, and waits for the handlers that run, for as
  long as the host's `ShutdownTimeout` (30 seconds by default). After that their cancellation token is cancelled, and their events are
  delivered to another instance. A handler that needs a hosted service of the application works until that service stops: one registered
  after the event host stops first.
- **A handler has to stop when its cancellation token is cancelled.** One that goes on after `MaxHandlingTime` takes the place of another event, and
  its own event may be delivered again beside it. The log then has an error with the event's name and ID.

### What no handler sees

These go to the dead-letter queue at once, since no later delivery would change them:

| Dead-letter reason | When                                                                                                          |
| ------------------ | ------------------------------------------------------------------------------------------------------------- |
| `Unreadable`       | The body isn't JSON the event can be read from, or doesn't say which derived type it is. The log says why.    |
| `UnknownEvent`     | The message's `cloudEvents_type` isn't the name of the event the host receives from the topic, or is missing. |
| `Invalid`          | The event breaks its [validation](../validation/) rules. The description says which.                          |

Only a body that is wrong is `Unreadable`. When reading it fails for another reason, such as an exception from a JSON converter of the application,
the event is delivered again like after any other exception, and the log has an error.

The rules are the event's own: attributes on a type marked `[Validate]`, or a `Validate` function, which can be in the application that
receives it. An event without rules is always valid. Rules for the `Received<TEvent>` request are not used, and LPAD3110 reports a
`Validate` function that declares some.

```csharp
public static partial class OnPaymentSettled
{
    private static void Validate(IValidationBuilder<PaymentSettled> v) => v.Ensure(x => x.Amount).GreaterThan(0);
}
```

A message from a service without LaunchPad is read too, as long as it is a CloudEvent in binary mode with the attribute names of
[the message](#the-message).

### Who a handler is

This is about an application with [`Rocket.Surgery.LaunchPad.Authorization`](../authorization/). There a request states who may send it, and a
received event is the exception: LaunchPad's receiver delivers it, and no access rule on it is asked. When anything else sends the request,
such as another handler or an endpoint, it is refused.

The handler has no user, so a request it sends that not everyone may send is refused. Name the service it works as on the event's request:

```csharp
[RunAsServiceIdentity("payments", "orders:write")]
public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);
```

The delivery's service scope then has that [service identity](../authorization/#background-work), so the requests the handler sends, and the
services that ask for the caller when they use it, see it. A service scope that the handler opens itself doesn't have it.

**A refusal rejects the event.** When a request the handler sends is refused with an exception that the handler doesn't catch
(`NotAuthenticatedException` or `NotAuthorizedException`), the event goes to the dead-letter queue with the reason `Refused`, since the next delivery
would be refused too. What the handler saved is rolled back by the [inbox](#handled-once). A request with a union response answers the
refusal as a case, and the handler decides what it means. Any other exception means another delivery. All of this is so without the package too.

### Settings for receiving

These are on `AzureServiceBusOptions`, beside those for [the namespace](#who-sends):

| Setting               | Default   | Meaning                                                                                                  |
| --------------------- | --------- | -------------------------------------------------------------------------------------------------------- |
| `Receive`             | on        | Off, this instance leaves the events to the others.                                                      |
| `MaxConcurrentEvents` | 10        | How many events of one subscription an instance handles at a time                                        |
| `MaxWaitingEvents`    | 100       | How many more events of one subscription can [wait for a retry](#retries) on an instance                 |
| `CountWaitingEvents`  | off       | On, every event that waits counts towards `MaxConcurrentEvents`, and `MaxWaitingEvents` has no effect.   |
| `MaxHandlingTime`     | 5 minutes | How long a handler may take. Then its cancellation token is cancelled, and the event is delivered again. |
| `RetryDelay`          | 2 seconds | The wait before the second delivery. It doubles with each one after that.                                |
| `MaxRetryDelay`       | 5 minutes | The longest wait                                                                                         |

An application doesn't receive while its [documents are written](#files-written-by-the-build) by the build.

### Receiving in Azure Functions

An Azure Functions application (isolated worker) receives with Service Bus triggers, so that Azure can stop it while there is nothing to
handle, and starts it for an event. Reference one package more, and the event hosts and handlers stay as they are above:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions" />
```

```csharp
var builder = FunctionsApplication.CreateBuilder(args);
using var host = await builder.ConfigureDovetail();
await host.RunAsync();
```

LaunchPad adds the functions when the application starts, one for each event its hosts receive. You write none, and functions of your own work
beside them. An application whose event hosts and handlers are all in a library needs no function of its own either.

The package only receives. An application whose handlers publish events over Azure Service Bus references
`Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` too.

Two application settings are needed. The first says where to receive from; its name is `ServiceBus`, unless `ServiceBusTriggerOptions.Connection`
says another. The second makes Azure Functions stop receiving before it stops the application:

```json
{
    "Values": {
        "ServiceBus__fullyQualifiedNamespace": "my-namespace.servicebus.windows.net",
        "FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING": "true"
    }
}
```

:::caution
Without `FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING` an event can end in the dead-letter queue without having been handled. Azure Functions then ends
the application's process first and goes on receiving for a moment. Each delivery in that moment fails at once, and the ten that a
subscription allows by default are used up. This is so for every Service Bus trigger, also those you write yourself. A warning when the application
starts says that the setting is missing. On Kubernetes it isn't needed.
:::

- **The namespace of `AzureServiceBusOptions` isn't used for receiving**, as it is Azure Functions that connects. Set it too, to the same namespace, in
  an application that also sends, or that creates its topics.
- **Without the first setting nothing is received**, and the application runs on. A warning when it starts says so.
- **A function is named after the topic and the subscription**, with an underscore for everything but letters and digits:
  `payment.settled` for `launch-control` is `payment_settled_launch_control`. That is the name in the portal and the logs, and in the setting
  `AzureWebJobs.payment_settled_launch_control.Disabled`. Where two names would be the same, each gets a hash at its end. An application with a function of
  its own by such a name doesn't start receiving.
- **Outcomes, retries and dead-letter reasons are the same**, and so are the spans.
- **The [inbox](#handled-once) is the same**, and an application that only receives needs nothing else to keep it small. Old events are deleted each
  time the application starts, and every hour while it runs.
- **What a handler publishes is saved with its changes**, but Azure may stop the application before the event is sent, which then waits until the
  application runs again. An application that also sends should [send on a timer](#sending-from-azure-functions). That timer then cleans the inbox too.
- **An event that waits for a retry keeps its function running**, and you pay for that time. It also takes one of the `maxConcurrentCalls` in `host.json`. Lower `MaxRetryDelay` to pay less: the ten deliveries are
  then used up sooner.
- **A run counts as a success whatever the handler answered**, since the function did its work. It fails only when the event could not be settled. Look at the logs, the `process` spans or the
  dead-letter queue for what failed, and not at the function's failures.
- **When the instance stops**, the cancellation tokens of its handlers are canceled, and events that aren't done are delivered again. That uses up
  one delivery.

What differs in the settings:

| Setting                                                         | In Azure Functions                                                                                                                                                                                                 |
| --------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Receive`                                                       | Off, there are no functions.                                                                                                                                                                                       |
| `MaxHandlingTime`                                               | A handler and the wait after it together also end 30 seconds before `functionTimeout` in `host.json` (5 minutes on the Consumption plan and 30 on the others, if it isn't set). A warning says so if you set more. |
| `RetryDelay`, `MaxRetryDelay`                                   | The same, within that time                                                                                                                                                                                         |
| `MaxConcurrentEvents`, `MaxWaitingEvents`, `CountWaitingEvents` | No effect, and a warning if you set one. Set `extensions.serviceBus.maxConcurrentCalls` in `host.json`.                                                                                                            |
| `ConfigureClient`, `Credential`                                 | Only for sending                                                                                                                                                                                                   |

:::caution
A handler that goes on after its cancellation token is canceled can reach `functionTimeout`. Azure Functions then ends the whole application, with
every other function that runs in it. Pass the token on.
:::

## Server-sent events

Reference `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents` in the application. The LaunchPad SDK can't add it, since every ASP.NET Core application
has server-sent events without a reference. Then map each event host:

```csharp
var app = await builder.ConfigureDovetail();
app.UseAuthentication();
app.UseAuthorization();
app.MapLaunchEvents();
```

`MapLaunchEvents()` is written beside the host, and [a Joint](../templates/) registers what it needs. An application without Joints calls
`services.AddLaunchEvents()` itself. An event host can be in a library too: the library's own Joint registers it, and the application maps it.

The host above answers `GET /events/launch` with an event stream. The route is `RoutePrefix` (`events` by default) and `Group` (the class
name without its `Events` suffix, in kebab-case), both settings of `[EventHost]`. It has no version, since one stream can carry events of
several. Each event arrives like this, with the ID of its publish, which is the same on every host:

```text
event: countdown.held
data: {"reason":"weather"}
id: 0193f0c2-6d0e-7b1c-9c5e-2f7d1a3b4c5d
```

The JSON is written with the application's HTTP JSON options. The endpoint is left out of the OpenAPI documents, which describe requests and
their answers; an [AsyncAPI document](#asyncapi-documents) describes it instead.

### Who receives an event

Every client that is connected to a host and passed its authorization gets every event the host lists. `[EventHost]` says who may connect:

| Setting                 | A client needs                                               |
| ----------------------- | ------------------------------------------------------------ |
| none of them            | to be authenticated                                          |
| `Policy`                | to pass every policy named                                   |
| `Roles`                 | to have one of the roles                                     |
| `AuthenticationSchemes` | to be authenticated by one of these schemes, not the default |
| `AllowAnonymous = true` | nothing; it can't be combined with the others                |

A host that says nothing asks for an authenticated user. An operation host that says nothing doesn't: an operation can still refuse in its
handler, and an event has none. The application needs `AddAuthentication()` and `AddAuthorization()` unless every host allows anonymous
clients.

With [`Rocket.Surgery.LaunchPad.Authorization`](../authorization/#event-hosts) a host takes the same access rules as a request, beside these settings, and
one that states neither is a build error.

A client of a host that names no policy or role has to pass the application's default policy, which asks for an authenticated user unless the
application changes it. That holds when you ask for more on the endpoint or a group it is in, as with
`RequireAuthorization(policy => ...)`, where ASP.NET Core would leave the default policy out. The fallback policy doesn't apply, as every
host has authorization of its own.

A policy can name authentication schemes too, the default policy included. ASP.NET Core adds them to the host's `AuthenticationSchemes`, so
a client signed in by any of them can connect. For a host that takes one scheme only, use policies that name no other.

Each setting is enforced or is an error:

- **Attributes that say who may connect have no effect on a host.** ASP.NET Core never sees the class, and SignalR reads the attributes of
  the hub LaunchPad generates. So `[Authorize]`, `[AllowAnonymous]`, `[Host]`, an MVC filter such as a `[TypeFilter]`, and
  Microsoft.Identity.Web's `[RequiredScope]` are LPAD4011 on the class of a host and on its `ConfigureEndpoint`, whatever the transport. An
  attribute with an interface only your application knows isn't recognised. Use the settings instead.
- **Nor do those of CORS, rate limiting and antiforgery**, which are LPAD4011 as well. Say it in `ConfigureEndpoint`: `RequireCors(...)`,
  `RequireRateLimiting(...)`, `DisableRateLimiting()` or `WithMetadata(new DisableCorsAttribute())`. A client only receives events, so there is
  no request to protect with an antiforgery token.
- **A setting has to name something.** An empty list, a blank name and a role or scheme with a comma in it (ASP.NET Core would split it)
  are LPAD4012. So is a value that can't be read while the host is generated: use a literal, or a constant that no other source generator
  writes. That goes for `Group` and `RoutePrefix` too, as a host on another path than you wrote may be out of reach of a rule in front of
  the application.

A host with one of these errors gets no `Add{Host}()` and no `Map{Host}()`, so turning the error off never opens it.

What you set for one event has to be readable too: the `Name` of its `[Event]`, and the `Version` and `Audience` in the host's list. One that
isn't is LPAD4012, over every transport, and only that event is left out. It would otherwise be sent under its type's name, or be described in
another document. The `Subscription` of a host over Azure Service Bus is LPAD4012 as well, and leaves out the host.

Authorization is checked when a client connects. The stream ends when the client's token or sign-in expires, and the client can connect again
with a new one. A client that signs out, or loses a role or a scope or whose token is revoked before that, keeps the stream it has until then,
or until it disconnects.

- The time is the one authentication gives: the expiry of a bearer token, or that of a sign-in cookie. A cookie that is renewed while the user
  works doesn't extend a stream that is open, so the stream ends when the cookie it began with would have, and the next one has the new cookie.
  Of several sign-ins, the one that expires first counts.
- A client whose token has expired by the time it connects is answered with 401, also in the minutes for which bearer authentication
  still accepts it (its clock skew).
- A client whose authentication names no expiry stays connected, and so does every client of a host with `AllowAnonymous`. Handlers for API
  keys and for token introspection often name none, although the token has one: set `ExpiresUtc` in the `AuthenticationProperties` of the ticket.
- `ServerSentEventsOptions.CloseOnAuthenticationExpiration = false` keeps every stream until its client leaves.

### What a client can rely on

- **A client gets the events published while it is connected.** There is no replay: `Last-Event-ID`
  is ignored, and what was published while a client was away is lost to it. A client that needs the current state reads it after connecting.
- **Only the publishing instance's clients get an event.** With several instances of an application, the clients of the others don't.
- **A slow client is disconnected**, not left to miss an event it can't know about. The connection is cut, so an `EventSource` connects again.
- **A client has to be able to start again.** An `EventSource` connects again by itself when a stream ends, but gives up when it is refused
  (401, 429 or 503). Listen to its `error` event, and make a new one when its `readyState` is `EventSource.CLOSED`.
- **A stream carries one host's events**, so a browser needs a connection for each host it listens to. Over HTTP/1.1 a browser allows about
  six for each origin, in all its tabs together. Serve event streams over HTTP/2 or later.

In a browser, listen to each event by name:

```js
const events = new EventSource('/events/launch');
events.addEventListener('RocketLaunched', (e) => console.log(JSON.parse(e.data)));
```

`EventSource` can't send an `Authorization` header. Sign its users in with a cookie, or read the stream with `fetch` or a client library
that can send headers. .NET reads one with `System.Net.ServerSentEvents.SseParser`.

### Settings

```csharp
services.Configure<ServerSentEventsOptions>(options =>
{
    options.ClientBufferCapacity = 1024;
    options.KeepAliveInterval = TimeSpan.FromSeconds(30);
});
```

| Option                            | Default    | Meaning                                                                                                |
| --------------------------------- | ---------- | ------------------------------------------------------------------------------------------------------ |
| `ClientBufferCapacity`            | 256        | How many events can wait for one client. A client that falls further behind is disconnected.           |
| `KeepAliveInterval`               | 15 seconds | How often a comment is sent, so no proxy closes a quiet connection. `Timeout.InfiniteTimeSpan`: never. |
| `CloseOnAuthenticationExpiration` | `true`     | Whether a stream ends when its client's token or sign-in expires.                                      |
| `MaxConnectionsPerUser`           | 100        | How many streams one user can have. One more is answered with 429. `null`: any number.                 |
| `MaxConnections`                  | 10,000     | How many streams all clients can have together. One more is answered with 503. `null`: any number.     |

The two limits protect the memory of an instance from a client that opens streams without end:

- They count for one instance of the application, over all its hosts for server-sent events. Two instances take twice as many.
- A user is known by the ID in the sign-in, the `NameIdentifier` or `sub` claim, and by who issued it. A client without one, such as an
  anonymous one, counts for `MaxConnections` only. To limit those by their address, put ASP.NET Core's rate limiting on the endpoint.
- A client is refused before its stream begins, and one that leaves makes room at once.

`Map{Host}()` returns the endpoint's convention builder, for anything else. A host can also configure its endpoint itself, wherever it is
mapped:

```csharp
public static partial class LaunchEvents
{
    static partial void ConfigureEndpoint(IEndpointConventionBuilder endpoint) => endpoint.RequireCors("dashboards");
}
```

## SignalR

Reference `Rocket.Surgery.LaunchPad.Events.Producers.SignalR` in the application, declare a host over SignalR and map it. As with server-sent events, the SDK
can't add the package, and a Joint registers what the host needs:

```csharp
[EventHost(EventTransport.SignalR, Policy = ["launch-control"])]
[Sends<RocketLaunched>]
[Sends<CountdownHeld>]
public static partial class LaunchUpdates;
```

```csharp
app.MapLaunchUpdates();
```

LaunchPad writes the hub, here at `/events/launch-updates`. A published event calls the client's method with the event's name, on every client
that is connected. The [settings of `[EventHost]`](#who-receives-an-event) say who may connect, as they do for server-sent events, and a host
that says nothing asks for an authenticated user. **A client can't call the server**: the hub has no methods.

The method gets two arguments, the event and its [CloudEvents](https://cloudevents.io) attributes:

```json
{ "reason": "weather" }
```

```json
{
    "id": "0193f0c2-6d0e-7b1c-9c5e-2f7d1a3b4c5d",
    "type": "countdown.held",
    "time": "2026-12-28T09:30:00+00:00",
    "traceparent": "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01"
}
```

`id` is the ID of the publish, the same on every host. `traceparent` is left out when there is no trace.

In a browser, with `@microsoft/signalr`:

```js
const connection = new signalR.HubConnectionBuilder().withUrl('/events/launch-updates').withAutomaticReconnect().build();
connection.on('countdown.held', (event, { id, traceparent }) => console.log(id, event.reason));
await connection.start();
```

In .NET, with `Microsoft.AspNetCore.SignalR.Client`:

```csharp
await using var connection = new HubConnectionBuilder().WithUrl("https://example.com/events/launch-updates").WithAutomaticReconnect().Build();
connection.On<CountdownHeld, JsonElement>("countdown.held", (held, attributes) => Console.WriteLine(held.Reason));
await connection.StartAsync();
```

- **A client gets the events published while it is connected**, as over server-sent events. A client that reconnects reads the current state
  again.
- **SignalR's clients ignore case in method names**, so two events of a host can't have names that differ only in case (LPAD4020).
- **A slow client is disconnected** when a message to it takes longer than the connection's `TransportSendTimeout`, 10 seconds by default.
- **A WebSocket can come from a page of another site.** CORS doesn't cover WebSockets, so where users sign in with a cookie that browsers
  send across sites, list the origins you expect in `WebSocketOptions.AllowedOrigins`.
- **A browser can't send an `Authorization` header with a WebSocket.** SignalR's client sends its access token as `access_token` in the query
  string instead, which the application's bearer authentication has to
  [read from there](https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz#built-in-jwt-authentication). LaunchPad's
  [request logging](../../guides/#request-logging) leaves the query string out unless the application asks for it.

### Configuring the hub

A host configures the hub's endpoints as over server-sent events, and its connections too:

```csharp
public static partial class LaunchUpdates
{
    static partial void ConfigureEndpoint(IEndpointConventionBuilder endpoint) => endpoint.RequireCors("dashboards");

    static partial void ConfigureConnections(HttpConnectionDispatcherOptions options) => options.TransportMaxBufferSize = 128 * 1024;
}
```

A client is disconnected when its token or sign-in expires, as over server-sent events. SignalR looks about once in a second. It knows only the
`AllowAnonymous` of the event host: where the application calls `AllowAnonymous()` on the endpoint or its group, turn
`CloseOnAuthenticationExpiration` off in `ConfigureConnections`. `SignalREventsOptions` has the settings of every host over SignalR:

```csharp
services.Configure<SignalREventsOptions>(options => options.MaxConnectionsPerUser = 20);
```

| Option                            | Default | Meaning                                                                                                |
| --------------------------------- | ------- | ------------------------------------------------------------------------------------------------------ |
| `CloseOnAuthenticationExpiration` | `true`  | Whether a client is disconnected when its token or sign-in expires.                                    |
| `MaxConnectionsPerUser`           | 100     | How many connections one user can have. One more is answered with 429. `null`: any number.             |
| `MaxConnections`                  | 10,000  | How many connections all clients can have together. One more is answered with 503. `null`: any number. |

- What a host sets in its `ConfigureConnections` comes last, so `options.CloseOnAuthenticationExpiration = false` there is for that host alone.
- SignalR's own `EnableAuthenticationRefresh`, which can be set there too, lets a client bring a new token to the connection it has.
- The limits count as they do for [server-sent events](#settings), and apart from those. An application's own hubs aren't counted.
- A client with `withAutomaticReconnect()` tries again when it was disconnected, and gives up after some tries. Connect it again in `onclose`.
- A client that polls and goes away without a word counts until SignalR gives it up, after 15 seconds
  (`ConnectionOptions.DisconnectTimeout`). One that has only negotiated doesn't count yet; SignalR forgets it after the same time.
- With SignalR's stateful reconnect (`AllowStatefulReconnects`) a client whose WebSocket was lost needs a place again when it comes back, and is
  refused if there is none.

### Several instances

Only the publishing instance's clients get an event, unless the application adds a SignalR backplane, such as
`services.AddSignalR().AddStackExchangeRedis(...)`, which carries it to the clients of every instance. The push then waits until the
backplane has taken the event. When it fails to, `PublishAsync` throws, or [after a commit](#when-clients-get-an-event) the failure is logged.

### JSON

An event is written with the application's HTTP JSON options, so it is the same JSON over both transports.

**This also changes the hubs an application writes itself.** LaunchPad
[doesn't use JSON reflection](../../guides/json-and-native-aot/), and SignalR has one set of JSON options for every hub. They get the JSON
contexts and converters of the HTTP JSON options after those they have, and no longer fall back to reflection: declare the arguments and
results of your own hubs in a JSON context, as you do the bodies of endpoints. The MSBuild property
`LaunchPadAspNetCoreJsonReflection=true` brings reflection back, for the endpoints and the hubs.

### MessagePack

JSON is the default. Clients can use SignalR's
[MessagePack protocol](https://learn.microsoft.com/aspnet/core/signalr/messagepackhubprotocol) too when the application references
`Microsoft.AspNetCore.SignalR.Protocols.MessagePack` and adds it:

```csharp
builder.Services.AddSignalR().AddMessagePackProtocol();
```

A client gets the same two arguments with the same names, whichever protocol it uses. The events need no MessagePack attributes: LaunchPad
turns the event's JSON into MessagePack itself, without MessagePack's serializer. So a value has the type it has in JSON:

| JSON                                        | MessagePack                                                            |
| ------------------------------------------- | ---------------------------------------------------------------------- |
| an object, by the names the JSON has        | a map with the same names                                              |
| a string, also for a date, an ID or an enum | a string, not MessagePack's timestamp                                  |
| a whole number that fits in 64 bits         | an integer                                                             |
| any other number                            | a 64-bit float, so a `decimal` of more than about 15 digits is rounded |

In JavaScript, with `@microsoft/signalr-protocol-msgpack`, add `.withHubProtocol(new signalR.protocols.msgpack.MessagePackHubProtocol())`
to the builder. The handlers stay the same.

**A .NET client can't read an event's own type over MessagePack.** MessagePack for C# looks for `Reason` where the event has `reason`, finds
nothing and gives an event with empty values, without an error. Declare a type with the names of the wire, or let the client use JSON:

```csharp
[MessagePackObject]
public sealed class CountdownHeldMessage
{
    [Key("reason")]
    public string? Reason { get; set; }
}
```

**MessagePack is for applications that don't use native AOT.** ASP.NET Core doesn't support its MessagePack protocol there: publishing one
that adds it warns (IL2026, IL2104, IL3053). Event hosts over JSON publish without a warning.

## AsyncAPI documents

[AsyncAPI](https://www.asyncapi.com/) describes events the way OpenAPI describes requests. The LaunchPad SDK adds
`Rocket.Surgery.LaunchPad.Events.AsyncApi` to a project, application or library, that references the package of a transport; `LaunchPadEnableEventsAsyncApi=false`
[leaves it out](../integration-packages/#events). Without the SDK, reference it yourself. A Joint does the rest:

- The application serves an AsyncAPI 3.1 document for each audience and version its event hosts list events for, at
  `/asyncapi/{documentName}.json`: `/asyncapi/internal.json`, `/asyncapi/public-v2.json`. They have the names of the
  [OpenAPI documents](../../guides/api-generators/#audiences), and like those they are served in every environment and to anyone.
- The Scalar viewer lists them after the OpenAPI documents, as `internal events` and `public-v2 events`.

A document has the address of each event host the application maps and the topic of each event it sends to or receives from Azure Service Bus, and the events
with their JSON schemas. An event the application receives is an operation with the action `receive`. An event that is on several hosts is an operation of each. What a client needs to connect to a host with
[access rules](../authorization/#event-hosts) is the `security` of its operations. The descriptions are the XML
documentation of the hosts and events, in projects that set `GenerateDocumentationFile`. A union is one message whose schema is any of its
cases. An `[Obsolete]` event is marked deprecated, with the dates of its
[`[Deprecated]`](../../guides/api-generators/#dated-deprecation-of-one-operation) as `x-deprecation-date` and `x-sunset-date`. What only the transport
knows is under `bindings`, in a field of its own:

- **`x-sse`**, for server-sent events, has the name a client listens for.
- **`x-signalr`**, for SignalR, has the `protocols` a client of the hub can speak and the `method` each event calls. The method's two
  `arguments` are the message's payload, which is the event, and its headers, which are the CloudEvents attributes. `messagepack` is one of the
  protocols only when the application [adds it](#messagepack).
- **`x-servicebus`**, for Azure Service Bus, has the `Subject` of a message the application sends and the `subscription` of one it receives. The [properties](#the-message) beside the body are the message's
  `headers`. The server is `{namespace}.servicebus.windows.net`, as only a deployment knows its namespace.

Every event and every type inside one is a schema of its own, named after the type, so a client generator has a name for each: objects, enums,
unions and their cases, and domain primitives. The OpenAPI documents name the same types the same way, starting with a capital:

```json
"rocketLaunched": {
  "type": "object",
  "properties": {
    "pad": { "type": "string" },
    "window": { "$ref": "#/components/schemas/launchWindow" },
    "crew": { "type": "array", "items": { "$ref": "#/components/schemas/astronaut" } },
    "outcome": { "anyOf": [{ "type": "null" }, { "$ref": "#/components/schemas/missionOutcome" }] },
    "commander": { "description": "Who leads the flight.", "allOf": [{ "$ref": "#/components/schemas/astronaut" }] }
  }
}
```

- **Text, numbers, dates, `Guid` and `Uri`, lists and dictionaries** have no name of their own and are written in place, as in OpenAPI. So is a
  member with a `[JsonConverter]` of its own, which isn't written as its type is.
- **What a member says of itself** (its description, that it can be null, its default and its `System.ComponentModel.DataAnnotations` rules)
  is beside the reference, and not in the schema of the type.
- **A domain primitive** has a name and no more: its schema allows any value. The OpenAPI documents describe its value too.
- **A type derived from another** (`[JsonDerivedType]`) is named after both where the other is expected, `vesselTug`, since it is written with
  its discriminator there.
- **Two types of one name** (`Landed` in two namespaces) get a number, `landed` and `landed2`. A nested type has the name of its container
  first, `countdownStateRunning`. Give them other names with `AsyncApiOptions.CreateSchemaReferenceId`.
- **Mark such types `[Event]`**, each of them. The JSON context LaunchPad writes has room for only one type of a name otherwise, and an event
  that needs the other can't be written, nor its document.
- **A union can't contain itself through a nullable member** (`RocketPart? Next` in one of its cases). `System.Text.Json` can't describe it, and
  the document answers 500. A list of the union, or a member of it that isn't nullable, works.

The rules of a [validator](../validation/) are not written into these schemas, unlike in OpenAPI.

To change a document, configure it by its name:

```csharp
services.Configure<AsyncApiOptions>("public-v2", options => options
    .WithInfo("Launches", "2.0")
    .AddServer("production", "events.example.com", "sse"));
```

Without a server of the transport's protocol, a document names the one it was asked from.

A worker serves nothing. [Its build writes its documents](#the-documents-of-a-worker), or ask for one in the process. With the package it
[needs the ASP.NET Core runtime](../integration-packages/#events):

```csharp
var provider = host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal");
var document = await provider.GetAsyncApiDocumentAsync(cancellationToken);
var json = document.SerializeAsJson(AsyncApiVersion.AsyncApi3_0); // the 3.x format, which the document says is 3.1.0
```

An application that applies no Joints calls `services.AddLaunchPadAsyncApi()` after its hosts' `Add{Host}()`, and `app.MapAsyncApi()`.

### Files written by the build

An application that writes its OpenAPI documents at build time writes the AsyncAPI ones too:

```xml
<PropertyGroup>
    <OpenApiGenerateDocumentsOnBuild>true</OpenApiGenerateDocumentsOnBuild>
</PropertyGroup>
<ItemGroup>
    <PackageReference Include="Microsoft.Extensions.ApiDescription.Server" PrivateAssets="all" />
</ItemGroup>
```

An AsyncAPI document is written as `{project}_{documentName}.json`, or `{project}_asyncapi-{documentName}.json` where an OpenAPI document has
that name. The build doesn't know where the application will run, so its files have the server `{host}`.

- `--openapi-version` in `OpenApiGenerateDocumentsOptions` has no effect in an application with this package. Set the version in the
  application: `services.ConfigureAll<OpenApiOptions>(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0)`.
- An application with this package that applies no Joints calls `services.AddLaunchPadAsyncApi()` even without an event host, or this build step
  fails ("Unable to find service type"). `LaunchPadEnableEventsAsyncApi=false` leaves the package out instead.
- A project with `<TargetFrameworks>` that is built or published with `-f` gets no files of either kind. Build it without `-f`.
- A build that changed nothing doesn't write the files again.

The build starts the application to write its documents, on a machine without its database, broker or settings. LaunchPad's receiver, its
outbox and what creates topics and subscriptions don't start then, and need no settings. The application's own hosted services do, and one
that throws fails the build. Such a service asks first, as does code before `ConfigureDovetail()` that needs a setting:

```csharp
// Rocket.Surgery.LaunchPad.Events
if (!DocumentBuild.IsRunning) builder.Services.AddHostedService<Countdown>();
```

It is true in that build only, whatever the application's name, settings, environment variables and arguments are.

### The documents of a worker

A worker opts in with one package, and its build writes a file for each of its documents, such as `obj/Launch.Control_internal.json`:

```xml
<PropertyGroup>
    <!-- optional: the files go to obj otherwise -->
    <OpenApiDocumentsDirectory>documents</OpenApiDocumentsDirectory>
</PropertyGroup>
<ItemGroup>
    <PackageReference Include="Microsoft.Extensions.ApiDescription.Server" PrivateAssets="all" />
</ItemGroup>
```

A worker isn't started for it. The build runs its program up to `ConfigureDovetail()`, which builds the host and ends the program there with
.NET's `HostAbortedException`, as `dotnet ef` does. So no hosted service starts, the application's own included, and nothing after that line
runs, such as a migration of the database. What the program does before that line does run: it has to work without the settings the build
doesn't have, or ask `DocumentBuild.IsRunning`.

The exception has to leave the program as it is. Await `ConfigureDovetail()`, as `.Result` and `.Wait()` wrap it in another, and let it pass
where the program catches everything: `catch (Exception e) when (e is not HostAbortedException)`.

- The file is byte for byte the document the running worker gives for itself.
- The documents are those of the first host the program builds, and only that one ends the program.
- A worker that applies no Joints is started, as a web application is, and its own hosted services with it.
- A worker without an event has no document, and this build step fails ("Unable to find any registered documents").

## Tracing

An application with [OpenTelemetry](../integration-packages/#opentelemetry), which the LaunchPad SDK adds, traces its events without any
setup. Publishing an event is part of the trace of the request that does it, and each event host that sends it adds a span:

```text
POST /launch                    the HTTP request, in its caller's trace
  publish RocketLaunched        IEventPublisher
    send RocketLaunched         one for each event host
    process RocketLaunched      each delivery, in the service that receives it
```

- The spans come from the activity source `EventsInstrumentation.Name` (`Rocket.Surgery.LaunchPad.Events`), which
  [a Joint](../templates/#the-foundation-templates) adds. An application without Joints calls `tracing.AddSource(EventsInstrumentation.Name)`.
- `messaging.message.id` on the spans is the event's ID, the one a client gets as `id`. On the send span, `launchpad.event.clients` is how many clients
  were connected, over server-sent events; SignalR doesn't say. An event that could not be sent marks both spans as failed, or its own alone after a commit,
  when the publish has ended.
- **An event the application receives is handled in the trace it carries.** The handler, the requests it sends and the events it publishes
  are all under `process RocketLaunched`, a span for each delivery with its number (`messaging.servicebus.message.delivery_count`) and
  outcome (`launchpad.event.outcome`: `done`, `retry` or `reject`). Anything but `done` marks it as failed. An event without a trace starts a
  new one.
- **A repeat the [inbox](#handled-once) skipped** has `launchpad.event.repeated` on that span, with the outcome `done`. The handler didn't run.
- **An event sent from the outbox stays in the trace of its request**, however long ago that ended: its row keeps the `traceparent` and
  `tracestate` of the publish. The message carries them under the names of CloudEvents, OpenTelemetry and the Azure SDKs, so a receiver
  continues the trace.
- **A SignalR client can continue the trace** with the `traceparent` it gets in the second argument.
- **A client over server-sent events can't join the trace**, as the format has no place for it. Log the event's ID in the client to find
  the trace that sent it.
- **Requests between services** carry the trace in their headers: ASP.NET Core and `HttpClient` do that, for HTTP and gRPC.

A log message of LaunchPad that names one event has the event's ID in the property `CloudEventId`: the `id` its receivers and clients get, by which the
logs of the applications that sent and received it can be searched. `EventId` is the ID of the log entry, as in every .NET log.

## Metrics and health

The same Joint gives OpenTelemetry the metrics of events, so an application that exports metrics has them without any setup. They come from
meters with the name `EventsInstrumentation.Name`. An application without Joints calls `metrics.AddMeter(EventsInstrumentation.Name)`.

| Metric                               | Unit         | Tags                                                                                                                 | What it says                                                                 |
| ------------------------------------ | ------------ | -------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------- |
| `launchpad.events.outbox.oldest_age` | `s`          | `launchpad.outbox`                                                                                                   | How long the event that is first in line has waited, 0 when none waits       |
| `launchpad.events.outbox.waiting`    | `{event}`    | `launchpad.outbox`                                                                                                   | How many events wait to be sent                                              |
| `launchpad.events.outbox.refused`    | `{event}`    | `launchpad.outbox`                                                                                                   | How many [refused events](#refused-events) the outbox keeps                  |
| `launchpad.events.refusals`          | `{event}`    | `launchpad.event.host`, `launchpad.event.name`                                                                       | A counter of the events the broker refused                                   |
| `launchpad.events.deliveries`        | `{delivery}` | `launchpad.event.host`, `launchpad.event.name`, `messaging.destination.subscription.name`, `launchpad.event.outcome` | A counter of the deliveries this instance handled: `done`, `retry`, `reject` |
| `launchpad.events.clients`           | `{client}`   | `launchpad.event.host`, `messaging.system` (`server_sent_events`, `signalr`)                                         | How many clients are connected to the event host on this instance            |

`launchpad.outbox` is the full name of the `DbContext`. No metric says which event or whose client it is: the traces and the log do.

**Worth an alert:**

- `launchpad.events.outbox.oldest_age` above what your receivers can wait. It is the one number that says that events don't get away,
  whether the broker is down, one event blocks its topic or nothing runs that sends. The number of waiting events says less, as many can
  wait for a second.
- `launchpad.events.outbox.refused` above 0, and any increase of `launchpad.events.deliveries` with the outcome `reject`. Each is an event that
  nobody handles unless somebody does something. A counter has no value before it counted something, so its first value is an increase too:
  `increase()` in Prometheus doesn't see that one.
- a share of `retry` among the deliveries that stays high. Azure Service Bus itself moves an event to the dead-letter queue after its last
  delivery, without telling the application, so that delivery is counted as a `retry`. Alert on the namespace's own metric for
  dead-lettered messages as well.

**Reading them:**

- **The three of the outbox are the database's**, and every instance reads the same one. Take the maximum over the instances and never the
  sum. The others are each instance's own, so add those up.
- **An instance reads the outbox every 15 seconds** (`OutboxOptions.MeasuringInterval`) and only while something listens to the metrics, also
  where it [doesn't send](#sending-from-azure-functions). It counts up to 10,000 events (`MaxMeasured`), so an outbox with more says that
  many.
- **There is no number while the database can't be read.** The instance logs a warning once.
- **A refused event that is [sent again](#refused-events) counts from its publish**, so `oldest_age` can be days until it is sent, and the health
  check answers `Degraded` for as long.
- **An event host has no `clients` before its first client connected**, and says 0 after its last one left. A client over long polling that
  goes without a word is counted until SignalR gives it up, after 15 seconds.

### The health check of an outbox

Each outbox has a health check, `outbox:` and the full name of its `DbContext`, with the tags `events` and `outbox`. An application with
[health checks](../../guides/health-checks/) has it without any setup. It reports `Degraded` when the event that is first in line has waited
for longer than `MaxAge`, and when the database can't be read or doesn't answer within 0.8 seconds, as a probe of Kubernetes has one second by
default. The report doesn't say why it couldn't be read, as it can be open to everybody: the log does. LaunchPad's readiness endpoint answers `Degraded` with 200, so the
application stays in rotation: a new instance couldn't send more than this one.

| `OutboxHealthOptions` | Default    | Meaning                                                                          |
| --------------------- | ---------- | -------------------------------------------------------------------------------- |
| `MaxAge`              | 5 minutes  | How long the event that is first in line may wait                                |
| `MaxWaiting`          | no limit   | How many events may wait. The outbox is counted that far then                    |
| `FailureStatus`       | `Degraded` | What it reports. `Unhealthy` makes the readiness endpoint answer 503 by default. |

Where a timer sends the outbox, `MaxAge` has to be longer than the time between two runs. The check answers with what the metrics counted
last, when that is less than `MeasuringInterval` ago, so probes don't add up to more queries. To leave the check out of an endpoint of your
own, filter by its tags.

## Native AOT

Event hosts over server-sent events and SignalR, and the AsyncAPI documents, work under native AOT and use no reflection for JSON. **The outbox and the inbox don't**, because
[Entity Framework Core](../../guides/json-and-native-aot/#what-isnt-supported-under-native-aot) doesn't, so neither does an event host that
sends over Azure Service Bus. One that only receives does with its inbox turned off (`Inbox = false`). `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` itself, the part that sends a message, does too.
Publishing an application with the documents prints [warnings of the library that writes them](../../guides/json-and-native-aot/#what-isnt-supported-under-native-aot).

LPAD1030 reports an event that no JSON context declares, and publishing
one throws. The JSON context LaunchPad writes covers the events of referenced libraries: those marked `[Event]`, and those listed by an
event host in a library, sent or received. For an event declared in the application's own project, or one of a library that marks nothing, declare a
[context of your own](../../guides/json-and-native-aot/#chaining-a-context-of-your-own). A library with an event host is told LPAD1030 all the
same, since it can't see the context of the application that will use it; `LaunchPadApiRequireJsonContext=false` in the library turns that off.

`System.Text.Json` warns (SYSLIB1227) about a union whose cases all have the same JSON shape in the project whose JSON context declares it,
as it couldn't tell them apart when reading. An event that is only sent is never read here, so the warning can be turned off on its union. A client can't tell the cases
apart either: list the cases as events of their own when it has to. An application that _receives_ such a union doesn't start until the union
has a classifier, such as `[JsonUnion(TypeClassifier = typeof(JsonUnionTypeStructuralClassifier))]`.

## Diagnostics

| ID       | Reported when                                                                                             |
| -------- | --------------------------------------------------------------------------------------------------------- |
| LPAD4001 | an event host is not a top-level static partial class; the code fix makes it one                          |
| LPAD4002 | the project doesn't reference the package of the host's transport                                         |
| LPAD4003 | a host lists an event to send, or to receive, twice                                                       |
| LPAD4004 | an event's name has other characters than letters, digits, `.`, `_` and `-`, or is `open` or `error`      |
| LPAD4005 | two events of a host have the same name                                                                   |
| LPAD4006 | a listed type can't be an event, such as an array or a type the host can't name                           |
| LPAD4007 | a version is not a number like `2.1` or a date like `2024-12-01`, with or without a status (`-beta`)      |
| LPAD4008 | two hosts have the same route                                                                             |
| LPAD4009 | a host lists no event, or a class lists events without `[EventHost]` (a warning)                          |
| LPAD4010 | a host allows anonymous clients and asks for authorization, with a setting or an access rule              |
| LPAD4011 | a host has an attribute that limits who may connect, such as `[Authorize]`, which has no effect there     |
| LPAD4012 | a setting of a host or an event is empty, blank or can't be read when the host is generated               |
| LPAD4020 | two events of a SignalR host have names that differ only in case                                          |
| LPAD4030 | a Service Bus host that sends names no `DbContext`, and the application has none or several               |
| LPAD4031 | the type a host names as its `DbContext` isn't one the application can have                               |
| LPAD4032 | an event's name can't be the name of a topic                                                              |
| LPAD4033 | two events have the same topic, or two Service Bus hosts send, or receive, one event                      |
| LPAD4034 | a host has a setting its transport doesn't use, such as `Policy` over Service Bus                         |
| LPAD4036 | a received event has no request derived from `Received<TEvent>` that can be used; the code fix writes one |
| LPAD4037 | a received event has several requests derived from `Received<TEvent>`                                     |
| LPAD4038 | a host that receives names no `Subscription`, or one that can't be the name of a subscription             |
| LPAD4039 | a host receives an event over a transport that only sends                                                 |
| LPAD4040 | a host that only receives names no `DbContext` for its inbox, and the application has none or several     |
| LPAD4041 | the project doesn't reference the package of the inbox                                                    |
