# LaunchPad carries events itself, with an outbox and an inbox on Entity Framework Core

LaunchPad sends and receives Azure Service Bus events with its own code on Microsoft's client, Azure.Messaging.ServiceBus, and not through a messaging library. A published event is saved in an outbox table in the same Entity Framework Core transaction as the application's data, and sent after commit. A received event's ID is saved in an inbox table in the same transaction as its handler's changes, so a repeat is skipped. Owning this code keeps Keryx the only mediator ([ADR-0012](0012-keryx-is-the-mediator.md)), keeps JSON off reflection ([ADR-0007](0007-no-json-reflection.md)), and makes the AsyncAPI document describe exactly what runs.

- **Promises.** Every committed event is sent at least once. The inbox handles an event once, for what its handler writes in the inbox's transaction. Order is not promised.
- **One sender.** The outbox is sent by the one instance that holds a lease in the database, with times from the database clock.
- **Databases.** Any relational database of EF Core, through its own queries and its transactions, and a `SELECT 1` before some commits; tested on PostgreSQL, SQL Server and SQLite. LaunchPad has no list of databases it allows, and only warns of one it isn't tested on. The application tries at startup what the outbox and the inbox count on, that a query neither sees nor waits for what another transaction has not committed, and stops without it, as on a SQL Server database without read committed snapshot isolation. One statement for one database is left: SQL Server is asked for `@@TRANCOUNT` before a `TransactionScope` commits, as nothing neutral tells that a nested transaction keeps it from committing.
- **Topology.** One topic per event. LaunchPad creates no topic and no subscription, in development and tests neither: it assumes that they exist, or will, by whatever sets up the namespace (Bicep, Terraform, Pulumi, an Aspire AppHost). An application runs with rights to send and receive, never to manage the namespace.
- **On the wire.** The event's JSON is the body, with CloudEvents attributes as message properties (binary mode, `cloudEvents_` prefix), so a service without LaunchPad can read and write it.
- **Tracing.** An event carries the trace it was published in, as the CloudEvents attributes `traceparent` and `tracestate`. The outbox stores it with the event, and the receiver continues it, so the request that published an event, its send and its handler are one trace. LaunchPad does this itself: Azure's client continues a trace only with an experimental switch, and would start from the outbox sender and not from the request.
- **Failures.** A handler that answers retry or throws is redelivered after a delay, then dead-lettered. An event that can never succeed (unreadable, unknown, invalid, rejected) goes to the dead-letter queue at once, with its reason.
- **Pushed events** (server-sent events, SignalR) skip the outbox. The publishing instance pushes them after commit, and SignalR's backplane, if the application has one, carries them further. A push can be lost if the process dies right after commit. The outbox says when its changes are committed, through a handle the publisher gives it with each event, so any outbox can do it and not only the one on Entity Framework Core. When the outbox can't keep an event, it isn't pushed either.

## Considered options

- **Wolverine.** MIT, with outboxes for seven databases. Rejected: with its dead-letter queue missing, its default listener mode lost a failing message, its CloudEvents support needs JSON reflection, one outbox mode silently loses application data with a plain `SaveChanges`, and it brings handlers of its own beside Keryx.
- **Mocha.** MIT. Rejected: its outbox is PostgreSQL only, it needs rights to manage the namespace at startup, it reads from a queue of its own, and its Service Bus transport has been stable only since August 2026.
- **NServiceBus and MassTransit 9.** Rejected for their licences.
- **An outbox library beside the plain client.** Rejected: those found were as young as Mocha, or were mediators themselves.
- **Database-specific SQL** for the inbox's insert and SQL Server's read of the outbox. Rejected in favor of EF Core alone, accepting an error log for each concurrent duplicate and the requirement on SQL Server.
- **A list of the databases it allows**, by the names of their providers. Rejected: it would keep out databases that work, and let in a SQL Server without the setting. The cost is that an application on a database nobody tested learns only what the check at startup covers.

## Consequences

- LaunchPad owns the edge cases a library would hide: the lease, retries that fit inside it, broker outages that must not count against an event, shutdown and trace context.
- Nothing on Entity Framework Core supports native AOT, because its own support is experimental: not the outbox, so no Service Bus publish, and not the inbox. The inbox is on by default and an event host can turn it off, so a receive-only service can run under native AOT if its handlers are safe to run twice.
- The outbox and inbox are a package of their own, not tied to Service Bus, so a later broker reuses them.

## Amended

Amended 2026-12-30: the outbox and the inbox are no longer to be one package. [ADR-0024](0024-event-packages-are-split-by-direction.md) splits them, and Azure Service Bus, by direction, with a base package for what both share. The rest of the decision stands.

Amended 2027-01-01: pushed events no longer wait for a commit. [ADR-0027](0027-a-push-does-not-wait-for-a-commit.md) replaces what "Pushed events" says above. With it go the statement for SQL Server under "Databases" and the `SELECT 1` before the application's own commits: only the inbox still runs one, before its own.
