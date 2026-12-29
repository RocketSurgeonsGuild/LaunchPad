# Design: events and AsyncAPI

Status: designed 2026-12-20, part of LaunchPad 2.0. Built so far: event hosts, the publish API, server-sent events ([#3500](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3500)) and SignalR ([#3502](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3502)); sending over Azure Service Bus through the outbox on PostgreSQL ([#3503](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3503)); one publish that reaches all of them after the commit ([#3508](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3508)); receiving through Keryx ([#3506](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3506)); and the AsyncAPI documents ([#3501](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3501)). [The docs](../src/content/docs/concepts/events.md) describe them. Everything else here is still a plan. The decisions are [ADR-0019](../adr/0019-events-are-declared-on-event-hosts.md), [ADR-0020](../adr/0020-launchpad-carries-events-itself.md), [ADR-0021](../adr/0021-bielu-writes-the-asyncapi-documents.md) and the amended [ADR-0018](../adr/0018-an-operation-declares-its-audience.md). The facts behind them, with their sources and what the spikes found, are in [`asyncapi-research.md`](asyncapi-research.md).

## Objective

An application declares the events it sends and receives. LaunchPad generates their delivery over Azure Service Bus, server-sent events and SignalR, and an AsyncAPI document for each audience and version, the way it generates the endpoints the OpenAPI documents describe.

Out of scope for 2.0: other brokers, ordered delivery, sending an event to one user or group, a SignalR client sending anything to the server, Service Bus filters and sessions, and listing stream operations in AsyncAPI.

## Declaring events

- An **event** is a plain type with no reference to Keryx, usually in the contracts project. It needs JSON metadata like any type that crosses the wire, so it belongs in the JSON context manifest.
- An **event host** is a partial class for one transport that lists, one by one, the events the application sends and, for Service Bus, those it receives. Each event has an audience (`Internal` by default) and can have a version. The host names the `DbContext` that holds its outbox and inbox, which can be left out when the application has only one.
- The audience and version are set on each listing, as on `[Operation<T>]` (ADR-0018), so one event can be public on one host and internal on another.
- One publish goes to every event host that lists the event. The application does not choose transports in code.
- An event listed on no host never leaves the process. Nothing is found by scanning.

These are the names that shipped:

```csharp
[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(LaunchDbContext), Subscription = "launch-control")]
[Sends<RocketLaunched>(Audience = ApiAudience.Public)]
[Receives<PaymentSettled>]
public static partial class LaunchEvents;

[EventHost(EventTransport.SignalR)]
[Sends<RocketLaunched>]
public static partial class LaunchUpdates;
```

## Sending

### Azure Service Bus

- **Outbox.** Publishing adds a row to the outbox in the host's `DbContext`, saved with the application's own changes. After commit, the one instance that holds the outbox's lease in the database sends it, with times taken from the database clock. Every committed event is sent at least once. Order is not promised. The sender deletes sent rows, and cleans up the inbox.
- **Topology.** One topic per event. The application's infrastructure code creates topics and subscriptions; an application runs with send and receive rights only. LaunchPad can create them from the event hosts for local development and tests.
- **On the wire.** The body is the event's JSON from the application's JSON context. The CloudEvents attributes are message properties in binary mode with the `cloudEvents_` prefix, written by hand, without JSON reflection. They include the [trace](#tracing).
- **What is kept and what is not.** An outage, a missing topic or a missing right says nothing about an event, so its row stays and the events of that topic wait before the next try. Only an event the topic can never take, because it is too large, is set aside, with the reason in its row.
- **The outbox knows no broker.** The events package under Foundation has the seams: `IEventOutbox<TEvent>`, which `IEventPublisher` calls before any push, and `IEventSender`, which says how many of the events it was given it sent and how long one send can take at most. The outbox does not start when that is longer than its lease. `IOutboxStore` is the third: where the committed events and the lease are kept, so an outbox needs no relational database. `IOutboxSender` sends from any of them, and is what the background service and a timer call.
- **Edge cases the spikes found**, which the sender handles: delete sent rows one key at a time (one delete of many keys stalled the sender on SQL Server), never count a broker outage against an event, and keep the client's retry options inside the lease. The client's defaults held one send for 126 seconds.

### Server-sent events and SignalR

- **After commit, without the outbox.** The publishing instance pushes the event to its own connected clients once the transaction commits. SignalR's backplane, if the application configures one, carries it to other instances. Server-sent events reach only the publishing instance's clients. A push can be lost if the process dies right after commit.
- **What the commit is.** For an event that is also on a Service Bus host, it is that of the outbox's row. A publish outside any transaction adds the row to the `DbContext`, and the later `SaveChanges` that writes it is the commit, whether Entity Framework Core opens a transaction for it or not. So such an event is never pushed at once. An event that only push hosts list has no row: it waits for the transaction that is open on the scope's `DbContext`, or around it, and is pushed at once when there is none.
- **The seam.** The publisher gives every outbox an `EventCommit` with the event, a parameter an outbox can't overlook. The outbox calls `CommittedAsync()` after its commit, or `AllCommittedAsync()` for the events of one transaction, and nothing after a rollback. Neither takes a cancellation token, since an analyzer would then ask for the request's. With several outboxes the push waits for all of them, and an outbox that throws stops it. `IEventTransaction` is the same for an event without an outbox. Neither names a database, so a document database can report its own commit.
- **On Entity Framework Core** an interceptor among the context's own services sees the commit, before the application's interceptors. What waits belongs to the transaction and not to the context, since contexts can share one and pooled contexts are used again. Edge cases it handles:
    - Npgsql uses one `NpgsqlTransaction` object again for each transaction of a connection. What waited for one that was only disposed is dropped when the next begins, or it would be pushed with that one's commit.
    - PostgreSQL answers the commit of a transaction in which a statement failed with a rollback, and Npgsql doesn't say so. Before each commit with waiting events a `SELECT 1` is run in it, which an aborted transaction refuses. It reads no table on purpose: serializable transactions that all read the outbox fail each other, and an execution strategy that retries refuses a query of Entity Framework Core's in a commit outside it. A `TransactionScope` is asked by a volatile enlistment while it prepares, which leaves Npgsql its commit in one step. That can't see it when the connection string has `No Reset On Close` and the connection is closed by then.
    - Entity Framework Core doesn't say which savepoint is rolled back to. So the rows of the events added since the first savepoint are read before the commit, and only those still there are pushed. One without a row, or whose row can't be read, is not pushed, and a warning says so. A rollback to a savepoint that the driver or SQL does isn't seen.
    - The driver's own commit of a transaction given to `UseTransaction` can't be seen. Nothing is pushed, and a warning says so when the scope ends.
    - A commit whose answer was lost pushes nothing, with a warning, even when an execution strategy finds out later that it happened: Entity Framework Core doesn't say so.
    - A `TransactionScope` says it is committed in an event of its own, which has to be waited for synchronously.
- **After the commit nothing can fail the caller.** A push doesn't get the request's cancellation token. All pushes of a commit together get 10 seconds, after which they are given up, since the commit holds its connection until they are done. One that fails is logged and marks its span. The pushes run in the order of the publishes, before the commit call returns.
- **Recipients.** Every client connected to the host and passing its authorization policy gets every event the host lists.
- **SignalR.** LaunchPad generates the hub of each event host and a sender that calls `SendAsync` by method name, so no `Hub<T>` is involved and it can run under native AOT. The method is the event's name. Its first argument is the event, its second the CloudEvents ID, type, time and `traceparent`. Both arguments are JSON before SignalR gets them, written with the HTTP JSON options, so an event that can't be written fails its publish instead of disconnecting the clients. SignalR's JSON options get the application's JSON context too, for the application's own hubs. Clients speak JSON, or MessagePack when the application adds SignalR's protocol for it: LaunchPad writes the arguments' JSON as MessagePack itself, so events need no attributes. ASP.NET Core doesn't support that protocol under native AOT. A client can't call the server over the hub.
- **Server-sent events.** One endpoint per event host, where the event name is the event's name. It is described in the AsyncAPI document only, and left out of OpenAPI.

## Receiving (Azure Service Bus)

- **Handler.** The receiving service declares one sealed request for each event it lists, derived from LaunchPad's abstract `Received<TEvent>`, with its one handler beside it (ADR-0019). Keryx is unchanged. The base also carries what the receiver knows about the message, such as its ID and delivery count, which LaunchPad sets, so the derived type only takes the event.
- **Subscription.** The host names it, with no default: a name taken from the application or the class would change, and lose events, when either is renamed. One event is received by one host of an application, and the same host may send it too.
- **Checks.** Keryx reports a request with no handler or with two. LaunchPad reports an event the host lists that has no request, or more than one, and a code fix writes the missing request, whose handler Keryx's own fix adds. The request and its handler can be in a referenced library.
- **Outcome.** The handler answers a fixed union from LaunchPad, `Outcome` in the events package, so that handling an event needs no reference to a broker: done completes the message, retry (with an optional delay) redelivers it later, reject (with a reason) dead-letters it at once. An exception means retry.
- **Validation.** One validator of LaunchPad's own for every received request runs the event's validator if it has one. An invalid event answers the reject case: for a received request, LaunchPad's validator behavior answers the outcome union's reject case where an operation's response has an `UnprocessableEntity` case, so LaunchPad registers how to make one and LPAD1045 knows the outcome union. The rules are the event's; rules for the request itself are an error (LPAD3110), as LaunchPad's validator would hide them. An unreadable or unknown message is dead-lettered at once too.
- **Retries.** Delayed between deliveries, then the broker's dead-letter queue. Azure Service Bus has no delay between deliveries, so the receiver keeps the message locked while it waits and then abandons it. That takes one of the instance's concurrent events, so an instance whose handlers all fail stops taking more, which is what an outage calls for. Scheduling a copy instead was rejected: it goes to the topic, so to every subscription, and it starts the delivery count again. The wait doubles from two seconds to five minutes, so the ten deliveries a subscription allows by default outlast a short outage. The reason of the last failure is a property of the message, as the broker's own dead-letter reason only says that the count was exceeded.
- **Settlement.** A message is settled after its handler is done, on the receiver's own lock renewal, which goes on while the application stops. A settlement that fails is logged and nothing more: the broker delivers the event again.
- **Stopping.** The receiver first stops taking messages, then gives back those that wait for a retry, and waits for the handlers that run for as long as the host lets it. In that order, so that an event that is given back doesn't come to the same instance again.
- **One scope for each delivery**, which the behaviors and the handler share. A behavior reads the event's ID from the request (`IReceivedEvent`).
- **In Azure Functions** ([#3566](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3566)) an application receives with Service Bus triggers instead of the receiver, so that it can be stopped while no event waits. LaunchPad writes no trigger files: the worker lets an application change the functions it reports to the host, and LaunchPad adds one for each subscription when the application starts. So event hosts of the application and of its libraries work alike, and a library needs nothing for it.
    - **The package is one of its own**, and referencing it is the switch. The timer's package stays without a broker, and an application that only sends doesn't get the trigger extension. The SDK never adds it.
    - **Running them** takes an executor of LaunchPad's, since the worker's is generated when the application is built and doesn't know these functions. It would run nothing, and the host would report a success. The joint puts LaunchPad's in front of it among the services. A middleware does it too, and was the first plan, but it depends on the order an application adds its own, and whether it runs can't be checked. Which executor the worker uses can: the application fails when it starts if that isn't LaunchPad's.
    - **No handler before the application has started.** The worker takes work while the application's own hosted services still start, so a delivery waits for them.
    - **One path.** What becomes of a delivery is decided by the same code as in the receiver (`EventDeliveryHandler`). A transport only says how a message is settled and when its lock is lost (`EventDelivery`). The receiver doesn't start where triggers are registered. The host completes nothing itself (`autoCompleteMessages` is off).
    - **Retry with a delay** holds the lock during the wait, as in the receiver. The host settles a message only while its function runs, so the function has to wait too, which costs its running time and one of the host's concurrent calls. Scheduling a copy was rejected for the reasons above, and giving the message back at once would use up ten deliveries in seconds.
    - **The lock** is renewed from the application. The host renews too, but for `maxAutoLockRenewalDuration`, five minutes by default, which the application can't see. As in the receiver it ends when a handler can no longer be within its time, so one that never returns doesn't keep the event.
    - **Time.** The host kills a worker whose function exceeds `functionTimeout`, and everything else that runs in it. So the handler and the wait together end 30 seconds before that. The limit is read the way the host does: the setting, `host.json`, the plan's default.
    - **Options** that belong to the host have no effect, and a warning says so when they are set: `MaxConcurrentEvents` is `maxConcurrentCalls` in `host.json`. The connection is the name of a setting (`ServiceBusTriggerOptions.Connection`), as the host's scaling reads it without the application.
    - **Names** are the topic and the subscription, with underscores: `payment_settled_launch_control`. They don't change with the class of the event host. No hyphens, as a function with one can't be disabled on Linux. A name that isn't unique, or is over the host's 128 characters, gets a hash of topic and subscription, which is all a worker process that is only asked to run a function has to go on.
    - **A failed handler doesn't fail its function.** The message is settled in it, with the reason, so the function did its work, and Azure's own figures show no failure. It does fail when the message could not be settled.
    - **A missing connection setting** is a warning when the application starts. The host only logs an error, and its other functions run on.
- **Inbox.** On by default, and an event host can turn it off; its handlers must then be safe to run twice. A behavior after validation records the event's ID in the same transaction as the handler's changes, and skips a repeat. IDs are kept 7 days by default. It covers only what the handler writes in that transaction: not effects outside the database, a handler that opens its own transaction, or a second `DbContext` that doesn't share the connection.

## Tracing

The request that publishes an event, the event's sending and its handling are one trace.

- **Publishing** is a producer span (`publish RocketLaunched`) of the trace it is called in, usually an HTTP request's. Its W3C `traceparent` and `tracestate` go with the event to every transport. When nothing collects LaunchPad's spans, the event carries the caller's trace instead, so the trace still isn't broken.
- **Sending** is a client span under the publish, one for each event host. It belongs to the publish and not to whatever runs at that moment, since the outbox and a push after commit send later.
- **The outbox** stores `traceparent` and `tracestate` in columns of the event's row. They are in its first migration, as adding them later would mean a migration in every application.
- **On Service Bus** they are the attributes of CloudEvents' distributed tracing extension, `cloudEvents_traceparent` and `cloudEvents_tracestate`. The message also has `traceparent`, `tracestate` and `Diagnostic-Id`, the names Azure's client reads, so a receiver without LaunchPad continues the trace. Azure's client adds its own only to a message that has none of them, so the sender's trace is not put over the event's.
- **Receiving** is a consumer span (`process RocketLaunched`) whose parent is the event's trace, around the scope the behaviors and the handler run in. Requests the handler sends and events it publishes continue the same trace. If Azure's client already started a span in that trace, LaunchPad's goes under it; a span of another trace is linked. Every delivery has a span of its own, with the delivery count and the outcome. Retry, reject and an exception mark it as failed, and a repeat the inbox skipped says so.
- **A message with no trace, or one that can't be parsed**, starts a new trace. It is never a reason to reject the message.
- **Pushed to clients.** SignalR's second argument carries `traceparent`. Server-sent events have no place for it, so a client's own spans can't join; the event's ID is on the spans and in the stream, and links the two.
- **Not carried:** W3C baggage, which can hold data that is not meant for whoever receives the event.
- **Collecting.** The spans come from the activity source `Rocket.Surgery.LaunchPad.Events`, which a joint adds to OpenTelemetry in every application that has it. Attributes follow OpenTelemetry's messaging conventions.
- **Tests.** One test for each transport goes from an HTTP request to the last span and checks that all of them are in one trace. For Service Bus that is on the emulator, through the outbox, with the publishing request already ended.

## Database

- PostgreSQL and SQL Server, through EF Core's own queries only. On SQL Server the outbox stops the application at startup unless read committed snapshot isolation is on.
- A joint adds the outbox, inbox and lease tables to the host's `DbContext` model. The sender inserts the lease row itself, since a row seeded with `HasData` would be in every migration. No `IDesignTimeDbContextFactory` is needed: `dotnet ef` takes the context from the application, tables included. A factory builds it without the joint, so an analyzer (LPAD5001) warns about one. Its fixes remove the factory, where the application is seen to make it needless, or have it apply the application's joints with a `JointDbContextOptionsBuilder`, a template Foundation writes into an application. A factory in a library has `modelBuilder.AddLaunchPadEvents()` in `OnModelCreating` instead, which the joint then skips.
- Native AOT is supported for server-sent events, SignalR, the AsyncAPI document and the Service Bus client, but not for anything on Entity Framework Core, whose own support is experimental: the outbox, so every Service Bus publish, and the inbox. A receive-only host with its inbox turned off supports native AOT.

## The AsyncAPI document

- **Writer.** Bielu.AspNetCore.AsyncApi, fed through a document transformer from the description LaunchPad's generator writes in a model of its own. Generated code never names Bielu's types.
- **Documents.** One for each audience and version that has events, named as the OpenAPI documents are, served at `/asyncapi/{documentName}.json`. The AsyncAPI package adds them to Scalar by registering an `ApiDocument` (`Rocket.Surgery.LaunchPad.AspNetCore`) for each, with titles that tell them apart from OpenAPI documents of the same name.
- **Service Bus.** Protocol `amqp`. The topic is the channel, and the subscription is an `x-servicebus` field on the receive operation. Filters and sessions are not described.
- **Extensions.** `x-servicebus`, `x-signalr` and `x-sse` under `bindings`, and `x-deprecation-date` and `x-sunset-date` as in OpenAPI. Dates are written as raw strings, since the object model rewrites date-like strings in the build machine's time zone.
- **SignalR.** Protocol `wss`. The hub is the channel. `x-signalr` has the hub's `protocols` on the channel, and the client's `method` and its two `arguments` on the message: `payload`, the event, and `headers`, the CloudEvents attributes. Which protocols the hub speaks depends on the services of the running application, so its host gives an `AddressBindingsFactory` in place of fixed text.
- **Union events.** One message whose schema is `anyOf` the cases. Each case is a schema of its own under `components`, named after its type, as in the OpenAPI documents ([#3543](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3543)). A `title` was the alternative. Corvus's generator ignores one and still calls the cases `AnyOf0Entity`, where from components it writes `Landed` and `Lost`, and a title would be repeated in every union that has the case. Two types of one name get a number (`landed2`).
- **Types inside an event** are named the same way, whatever has a name in the OpenAPI documents: objects, enums, unions, domain primitives and derived types. Simple values, lists and dictionaries stay in place, as there. A member that says something of its own refers to the type in an `allOf`, and one that can be null in an `anyOf` with null; not `oneOf`, which null fails when the type may be null itself.
- **What a transport adds.** Its generator describes the host in `EventHostMetadata` and each event in an `EventListing`: protocol, server, address, direction, headers, and its `x-` fields as JSON text for the document's `bindings`. The AsyncAPI package writes them without knowing the transport.
- **Hosts that aren't mapped** are left out, as nobody can connect to them. A host with no endpoint of its own, as on a broker, is always in.
- **Schemas** come from the application's HTTP JSON options. The rules of a validator are not written into them, unlike in OpenAPI.
- **Registration.** The package puts back the services Bielu removes, so the order of registration doesn't matter, and writes a module initializer into the application (ADR-0021). `test/Api/Aot/verify.sh` proves inside a LaunchPad application that the build writes both kinds of file and that every document answers under native AOT, the same as under JIT. Known costs: the initializer relies on the undocumented order of `AppDomain.GetAssemblies()`, the build's `--openapi-version` is not passed on (the OpenAPI file comes out as 3.2.0), and a project with `TargetFrameworks` gets no files of either kind when it is built with `-f`, which LaunchPad's AOT sample publish passes.
- **Worker services** should write their document at build time, through `Microsoft.Extensions.ApiDescription.Server`, which no LaunchPad package adds today. A test writes the document of an application without endpoints; its build is untested, and comes with the first transport a worker service can use. Receivers and the outbox sender must not start during that build.
- **Vocabulary.** AsyncAPI's channel and operation appear only inside the document and the code that writes it.

## Packages

| Package                        | Holds                                                                                                                              |
| ------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------- |
| Foundation                     | What an application declares events with                                                                                           |
| The events package             | The publisher, the outcome union, what a transport and an outbox implement, the sender of any outbox and its background service    |
| The Azure Service Bus package  | Sender, receiver and the joints                                                                                                    |
| The receiving package          | `Received<TEvent>`; the only one that depends on Keryx                                                                             |
| The outbox and inbox package   | The store on Entity Framework Core: tables and lease; inbox behavior (a template, as Keryx behaviors are); not tied to Service Bus |
| The Azure Functions package    | A timer that sends any outbox, where no application is always running                                                              |
| The Azure Functions triggers   | A Service Bus trigger for each event an application receives, in place of the receiver                                             |
| The server-sent events package | The endpoint of each event host                                                                                                    |
| The SignalR package            | The generated hubs and senders                                                                                                     |
| The AsyncAPI package           | The Bielu adapter, the module initializer's template, the Scalar listing                                                           |

The generators go in LaunchPad's one analyzer assembly ([ADR-0004](../adr/0004-one-generator-assembly.md)). The LaunchPad SDK adds the AsyncAPI package when a project references the package of an event transport, and `LaunchPadEnableAsyncApi=false` leaves it out. It adds the Azure Service Bus package to an ASP.NET Core application that references `Azure.Messaging.ServiceBus`, and the outbox package where a project has that one beside the PostgreSQL provider of Entity Framework Core, and the receiving package where a project has it beside Keryx. The packages of server-sent events, SignalR and Azure Functions (both) are the application's to reference: nothing else it references says that it wants them. The events package is `Rocket.Surgery.LaunchPad.Foundation.Events`, the server-sent events package is `Rocket.Surgery.LaunchPad.ServerSentEvents`, the SignalR package `Rocket.Surgery.LaunchPad.SignalR`, the AsyncAPI package `Rocket.Surgery.LaunchPad.AsyncApi`, the Azure Service Bus package `Rocket.Surgery.LaunchPad.AzureServiceBus` and the outbox and inbox package `Rocket.Surgery.LaunchPad.EntityFramework.Events`, the Azure Functions packages `Rocket.Surgery.LaunchPad.AzureFunctions.Events` and `Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus`, and the receiving package `Rocket.Surgery.LaunchPad.Foundation.Events.Receiving`.

## Testing

- Integration tests run on PostgreSQL and SQL Server and [Floci's Service Bus emulator](https://floci.io/floci-az/services/service-bus/), in containers, in CI. Unlike Microsoft's emulator, it needs no licence to be accepted and no SQL Server. It proves nothing about authentication, roles, TLS or throttling.
- Applications built from the packed packages receive in the real Azure Functions host (`func`), in `test/Sdk.Tests`. CI installs it for that job alone. It is the host of Azure without what is around it: scaling, and stopping an instance for good.
- One sample shows events on PostgreSQL through Aspire.
- The AOT tests list the known warnings of Bielu and its object model.

## Dependencies and risks

- **Keryx** needs no change for events. Its draft PR 11, which removes `IStreamRequest<T>`, is open.
- **Azure Functions:** the hooks of the worker LaunchPad relies on, `IFunctionMetadataTransformer` and `IFunctionExecutor`, are public but little used. The host's messages between worker and host are not touched.
- **Untested:**
    - receiving on a plan of Azure that scales to zero: that a waiting event starts the application, and what a stopping instance does to a handler
    - the SignalR sender with a real backplane, the startup check on SQL Server and the analyzer for design-time factories
    - the AsyncAPI document of a worker service, written by its build
    - the emulator, the client and the outbox on linux-x64, which LaunchPad's CI runs on, and anything against a real Azure namespace
    - tracing across the Service Bus emulator, and beside the spans of Azure's client
    - the inbox on PostgreSQL when a handler catches a failed SQL statement, which aborts the whole transaction and fails at every delivery
- **Bielu** has had three major versions since August 2026 and is mostly one author's work. Nothing is reported upstream, by choice, so the workaround stays as long as Bielu replaces OpenAPI's document provider.
