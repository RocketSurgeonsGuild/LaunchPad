# Design: events and AsyncAPI

Status: designed 2026-12-20, part of LaunchPad 2.0. Built so far: event hosts, the publish API and server-sent events ([#3500](https://github.com/RocketSurgeonsGuild/LaunchPad/issues/3500), described in [the docs](../src/content/docs/concepts/events.md)), which push at once, as nothing ties a publish to a transaction yet. Everything else here is still a plan. The decisions are [ADR-0019](../adr/0019-events-are-declared-on-event-hosts.md), [ADR-0020](../adr/0020-launchpad-carries-events-itself.md), [ADR-0021](../adr/0021-bielu-writes-the-asyncapi-documents.md) and the amended [ADR-0018](../adr/0018-an-operation-declares-its-audience.md). The facts behind them, with their sources and what the spikes found, are in [`asyncapi-research.md`](asyncapi-research.md).

## Objective

An application declares the events it sends and receives. LaunchPad generates their delivery over Azure Service Bus, server-sent events and SignalR, and an AsyncAPI document for each audience and version, the way it generates the endpoints the OpenAPI documents describe.

Out of scope for 2.0: other brokers, ordered delivery, sending an event to one user or group, a SignalR client sending anything to the server, Service Bus filters and sessions, and listing stream operations in AsyncAPI.

## Declaring events

- An **event** is a plain type with no reference to Keryx, usually in the contracts project. It needs JSON metadata like any type that crosses the wire, so it belongs in the JSON context manifest.
- An **event host** is a partial class for one transport that lists, one by one, the events the application sends and, for Service Bus, those it receives. Each event has an audience (`Internal` by default) and can have a version. The host names the `DbContext` that holds its outbox and inbox, which can be left out when the application has only one.
- The audience and version are set on each listing, as on `[Operation<T>]` (ADR-0018), so one event can be public on one host and internal on another.
- One publish goes to every event host that lists the event. The application does not choose transports in code.
- An event listed on no host never leaves the process. Nothing is found by scanning.

`[EventHost]`, `[Sends<T>]` and `[Event]` are the names that shipped. `[Receives<T>]`, the other transports and `DbContext` below are illustration only:

```csharp
[EventHost(EventTransport.AzureServiceBus, DbContext = typeof(LaunchDbContext))]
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
- **On the wire.** The body is the event's JSON from the application's JSON context. The CloudEvents attributes are message properties in binary mode with the `cloudEvents_` prefix, written by hand, without JSON reflection.
- **Edge cases the spikes found**, which the sender handles: delete sent rows one key at a time (one delete of many keys stalled the sender on SQL Server), never count a broker outage against an event, and keep the client's retry options inside the lease. The client's defaults held one send for 126 seconds.

### Server-sent events and SignalR

- **After commit, without the outbox.** The publishing instance pushes the event to its own connected clients once the transaction commits. SignalR's backplane, if the application configures one, carries it to other instances. Server-sent events reach only the publishing instance's clients. A push can be lost if the process dies right after commit.
- **Recipients.** Every client connected to the host and passing its authorization policy gets every event the host lists.
- **SignalR.** LaunchPad generates the hub of each event host and a sender that calls `SendAsync` by method name, so no `Hub<T>` is involved and it can run under native AOT. The method is the event's name. Its first argument is the event, its second the CloudEvents ID, type and time. SignalR's JSON options get the application's JSON context. A client can't call the server over the hub.
- **Server-sent events.** One endpoint per event host, where the event name is the event's name. It is described in the AsyncAPI document only, and left out of OpenAPI.

## Receiving (Azure Service Bus)

- **Handler.** Keryx gains a generic `Received<TEvent>` request. A receiving service has exactly one handler for each event it lists, and LaunchPad reports an event with no handler or with two.
- **Outcome.** The handler answers a fixed union from LaunchPad: done completes the message, retry (with an optional delay) redelivers it later, reject (with a reason) dead-letters it at once. An exception means retry.
- **Validation.** One validator of LaunchPad's own for every received request runs the event's validator if it has one. An invalid event answers the reject case: for a received request, LaunchPad's validator behavior answers the outcome union's reject case where an operation's response has an `UnprocessableEntity` case, so that behavior and LPAD1045 learn the outcome union. An unreadable or unknown message is dead-lettered at once too.
- **Retries.** Delayed between deliveries, then the broker's dead-letter queue, with the reason.
- **Inbox.** On by default, and an event host can turn it off; its handlers must then be safe to run twice. A behavior after validation records the event's ID in the same transaction as the handler's changes, and skips a repeat. IDs are kept 7 days by default. It covers only what the handler writes in that transaction: not effects outside the database, a handler that opens its own transaction, or a second `DbContext` that doesn't share the connection.

## Database

- PostgreSQL and SQL Server, through EF Core's own queries only. On SQL Server the outbox stops the application at startup unless read committed snapshot isolation is on.
- A joint adds the outbox, inbox and lease tables to the host's `DbContext` model. The sender inserts the lease row itself, since a row seeded with `HasData` would be in every migration. An analyzer warns when that context has an `IDesignTimeDbContextFactory`, which builds it without the joint, and its fix adds `modelBuilder.AddLaunchPadEvents()` to `OnModelCreating`, which the joint then skips.
- Native AOT is supported for server-sent events, SignalR, the AsyncAPI document and the Service Bus client, but not for anything on Entity Framework Core, whose own support is experimental: the outbox, so every Service Bus publish, and the inbox. A receive-only host with its inbox turned off supports native AOT.

## The AsyncAPI document

- **Writer.** Bielu.AspNetCore.AsyncApi, fed through a document transformer from the description LaunchPad's generator writes in a model of its own. Generated code never names Bielu's types.
- **Documents.** One for each audience and version that has events, named as the OpenAPI documents are, served at `/asyncapi/{documentName}.json`. The AsyncAPI package adds them to Scalar, with titles that tell them apart from OpenAPI documents of the same name.
- **Service Bus.** Protocol `amqp`. The topic is the channel, and the subscription is an `x-servicebus` field on the receive operation. Filters and sessions are not described.
- **Extensions.** `x-servicebus`, `x-signalr` and `x-sse` under `bindings`, and `x-deprecation-date` and `x-sunset-date` as in OpenAPI. Dates are written as raw strings, since the object model rewrites date-like strings in the build machine's time zone.
- **Union events.** One message whose schema is `anyOf` the cases.
- **Registration.** AsyncAPI is registered before OpenAPI, with a module initializer the AsyncAPI package writes into the application and the services Bielu removed put back (ADR-0021). In throwaway applications every endpoint worked under native AOT and the build wrote both kinds of file; inside LaunchPad it is untested. Known costs: the initializer relies on the undocumented order of `AppDomain.GetAssemblies()`, the build's `--openapi-version` is not passed on (the OpenAPI file came out as 3.2.0, not 3.0.4), and no files are written when building with `-f`, which LaunchPad's AOT sample publish passes.
- **Worker services** write their document at build time, through `Microsoft.Extensions.ApiDescription.Server`, which no LaunchPad package adds today. Receivers and the outbox sender must not start during that build.
- **Vocabulary.** AsyncAPI's channel and operation appear only inside the document and the code that writes it.

## Packages

| Package                        | Holds                                                                                                          |
| ------------------------------ | -------------------------------------------------------------------------------------------------------------- |
| Foundation                     | What an application declares events with, and the outcome union                                                |
| The Azure Service Bus package  | Sender, receiver and the joints                                                                                |
| The outbox and inbox package   | Tables, lease, background sender, inbox behavior (a template, as Keryx behaviors are); not tied to Service Bus |
| The server-sent events package | The endpoint of each event host                                                                                |
| The SignalR package            | The generated hubs and senders                                                                                 |
| The AsyncAPI package           | The Bielu adapter, the registration order and its template, the Scalar listing                                 |

The generators go in LaunchPad's one analyzer assembly ([ADR-0004](../adr/0004-one-generator-assembly.md)). The LaunchPad SDK adds the AsyncAPI package when a project references an event transport, and `LaunchPadEnableAsyncApi=false` leaves it out. The server-sent events package is `Rocket.Surgery.LaunchPad.ServerSentEvents`; the other names are not chosen yet.

## Testing

- Integration tests run on PostgreSQL and SQL Server and Microsoft's Service Bus emulator, in containers, in CI. The emulator needs an x64 SQL Server image, which runs under emulation on Apple computers.
- One sample shows events on PostgreSQL through Aspire.
- The AOT tests list the known warnings of Bielu and its object model.

## Dependencies and risks

- **Keryx** must release `Received<TEvent>` before LaunchPad 2.0. Its draft PR 11, which removes `IStreamRequest<T>`, is open as well.
- **Untested:**
    - the generated SignalR sender, the startup check on SQL Server and the analyzer for design-time factories
    - Bielu and the module initializer inside a LaunchPad application, under native AOT
    - the emulator, the client and the outbox on linux-x64, which LaunchPad's CI runs on, and anything against a real Azure namespace
    - `Received<TEvent>` with its handler in a referenced library
    - the inbox on PostgreSQL when a handler catches a failed SQL statement, which aborts the whole transaction and fails at every delivery
- **ADR-0012** says a handler is in the same assembly as its request. `Received<TEvent>` is the exception, which ADR-0019 records.
- **Bielu** has had three major versions since August 2026 and is mostly one author's work. Nothing is reported upstream, by choice, so the workaround stays as long as Bielu replaces OpenAPI's document provider.
