---
title: Events
description: An event says something happened. An application lists the events it sends on event hosts, and publishing one pushes it as JSON to the clients connected to each host that lists it.
---

An **event** is a message that says something happened, sent to other processes without any of them asking for it. An application lists
the events it sends on an **event host**, a class for one transport, the way an [operation host](../operations/) lists operations.
LaunchPad writes the code that carries them. One publish sends the event over every event host that lists it.

There are two transports so far: [server-sent events](#server-sent-events) and [SignalR](#signalr). The reasons behind the design are in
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

Inject `IEventPublisher`, which every LaunchPad application has:

```csharp
public static partial class LaunchRocket
{
    public record Request(Guid Id) : IRequest<Response>;

    public record Response(DateTimeOffset LaunchedAt);

    private static async ValueTask<Response> Handle(Request request, IEventPublisher events, TimeProvider time, CancellationToken cancellationToken)
    {
        // ... save the launch with cancellationToken, and commit it
        await events.PublishAsync(new RocketLaunched(request.Id, "39A"), CancellationToken.None);
        return new(time.GetUtcNow());
    }
}
```

- **Publishing sends the event at once.** Publish after the transaction has committed: one that rolls back later doesn't take the event
  back. Publishing with the transaction comes with a later release.
- **Don't pass the request's cancellation token once something is saved.** `PublishAsync` stops when its token is cancelled, so a caller that
  disconnects between the commit and the publish would lose the event for everyone. Pass `CancellationToken.None`, as above: publishing
  doesn't wait for clients, so there is little to cancel.
- **The type argument decides which hosts get the event**, not the type of the value. A union is listed and published as the union, and
  written as its case: `PublishAsync<MissionOutcome>(new Landed("LZ-1"))`.
- **Publishing doesn't wait for clients.** The task completes when every host has queued the event for its clients, or has given it to
  SignalR's [backplane](#several-instances).
- **The publisher is a scoped service.** A singleton, such as a background service, creates a scope to publish.
- When a host fails, for example because no JSON context declares the event, the other hosts still get the event, and `PublishAsync` throws
  the failure.

## Server-sent events

Reference `Rocket.Surgery.LaunchPad.ServerSentEvents` in the application; the LaunchPad SDK doesn't add it. Then map each event host:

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

| Setting                 | A client needs                                              |
| ----------------------- | ----------------------------------------------------------- |
| none of them            | to be authenticated                                         |
| `Policy`                | to pass every policy named                                  |
| `Roles`                 | to have one of the roles                                    |
| `AuthenticationSchemes` | to be authenticated by one of these, not the default scheme |
| `AllowAnonymous = true` | nothing; it can't be combined with the others               |

A host that says nothing asks for an authenticated user. An operation host that says nothing doesn't: an operation can still refuse in its
handler, and an event has none. The application needs `AddAuthentication()` and `AddAuthorization()` unless every host allows anonymous
clients.

Authorization is checked when a client connects. A client whose token expires, or who loses a role, keeps the stream it has until it
disconnects.

### What a client can rely on

- **A client gets the events published while it is connected.** There is no replay: `Last-Event-ID`
  is ignored, and what was published while a client was away is lost to it. A client that needs the current state reads it after connecting.
- **Only the publishing instance's clients get an event.** With several instances of an application, the clients of the others don't.
- **A slow client is disconnected**, not left to miss an event it can't know about. The connection is cut, so an `EventSource` connects again.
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

| Option                 | Default    | Meaning                                                                                                |
| ---------------------- | ---------- | ------------------------------------------------------------------------------------------------------ |
| `ClientBufferCapacity` | 256        | How many events can wait for one client. A client that falls further behind is disconnected.           |
| `KeepAliveInterval`    | 15 seconds | How often a comment is sent, so no proxy closes a quiet connection. `Timeout.InfiniteTimeSpan`: never. |

`Map{Host}()` returns the endpoint's convention builder, for anything else. A host can also configure its endpoint itself, wherever it is
mapped:

```csharp
public static partial class LaunchEvents
{
    static partial void ConfigureEndpoint(IEndpointConventionBuilder endpoint) => endpoint.RequireCors("dashboards");
}
```

## SignalR

Reference `Rocket.Surgery.LaunchPad.SignalR` in the application, declare a host over SignalR and map it. As with server-sent events, a Joint
registers what the host needs:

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
- **A browser can't send an `Authorization` header with a WebSocket.** SignalR's client sends its access token as `access_token` in the query
  string instead, which the application's bearer authentication has to
  [read from there](https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz#built-in-jwt-authentication).

### Configuring the hub

A host configures the hub's endpoints as over server-sent events, and its connections too:

```csharp
public static partial class LaunchUpdates
{
    static partial void ConfigureEndpoint(IEndpointConventionBuilder endpoint) => endpoint.RequireCors("dashboards");

    static partial void ConfigureConnections(HttpConnectionDispatcherOptions options) => options.CloseOnAuthenticationExpiration = true;
}
```

`CloseOnAuthenticationExpiration` disconnects a client when its token expires. Without it, a client keeps the connection it has.

### Several instances

Only the publishing instance's clients get an event, unless the application adds a SignalR backplane, such as
`services.AddSignalR().AddStackExchangeRedis(...)`, which carries it to the clients of every instance. Publishing then waits until the
backplane has taken the event, and throws when it fails to.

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

[AsyncAPI](https://www.asyncapi.com/) describes events the way OpenAPI describes requests. Reference `Rocket.Surgery.LaunchPad.AsyncApi` in
the application, or in the library that has its event hosts; the LaunchPad SDK doesn't add it. A Joint does the rest:

- The application serves an AsyncAPI 3.1 document for each audience and version its event hosts list events for, at
  `/asyncapi/{documentName}.json`: `/asyncapi/internal.json`, `/asyncapi/public-v2.json`. They have the names of the
  [OpenAPI documents](../../guides/api-generators/#audiences), and like those they are served in every environment and to anyone.
- The Scalar viewer lists them after the OpenAPI documents, as `internal events` and `public-v2 events`.

A document has the address of each event host the application maps, and its events with their JSON schemas. The descriptions are the XML
documentation of the hosts and events, in projects that set `GenerateDocumentationFile`. A union is one message whose schema is any of its
cases. An `[Obsolete]` event is marked deprecated, with the dates of its
[`[Deprecated]`](../../guides/api-generators/#dated-deprecation-of-one-operation) as `x-deprecation-date` and `x-sunset-date`. What only the transport
knows is under `bindings`, in a field of its own:

- `x-sse`, for server-sent events, has the name a client listens for.
- `x-signalr`, for SignalR, has the `protocols` a client of the hub can speak and the `method` each event calls. The method's two `arguments`
  are the message's payload, which is the event, and its headers, which are the CloudEvents attributes. `messagepack` is one of the protocols
  only when the application [adds it](#messagepack).

An event that is on hosts of both transports is in the document once for each.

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
- A project with `<TargetFrameworks>` that is built or published with `-f` gets no files of either kind. Build it without `-f`.

## Tracing

An application with [OpenTelemetry](../integration-packages/#opentelemetry), which the LaunchPad SDK adds, traces its events without any
setup. Publishing an event is part of the trace of the request that does it, and each event host that sends it adds a span:

```text
POST /launch                    the HTTP request, in its caller's trace
  publish RocketLaunched        IEventPublisher
    send RocketLaunched         one for each event host
```

- The spans come from the activity source `EventsInstrumentation.Name` (`Rocket.Surgery.LaunchPad.Events`), which
  [a Joint](../templates/#the-foundation-templates) adds. An application without Joints calls `tracing.AddSource(EventsInstrumentation.Name)`.
- `messaging.message.id` on the spans is the event's ID, the one a client gets as `id`. On the send span, `launchpad.event.clients` is how many clients
  were connected, over server-sent events; SignalR doesn't say. An event that could not be sent marks both spans as failed.
- **A SignalR client can continue the trace** with the `traceparent` it gets in the second argument.
- **A client over server-sent events can't join the trace**, as the format has no place for it. Log the event's ID in the client to find
  the trace that sent it.
- **Requests between services** carry the trace in their headers: ASP.NET Core and `HttpClient` do that, for HTTP and gRPC.

## Native AOT

Event hosts and their AsyncAPI documents work under native AOT and use no reflection for JSON. Publishing an application with the documents
prints [warnings of the library that writes them](../../guides/json-and-native-aot/#what-isnt-supported-under-native-aot). LPAD1030 reports an event that no JSON context declares, and publishing
one throws. The JSON context LaunchPad writes covers the events of referenced libraries: those marked `[Event]`, and those listed by an
event host in a library. For an event declared in the application's own project, or one of a library that marks nothing, declare a
[context of your own](../../guides/json-and-native-aot/#chaining-a-context-of-your-own). A library with an event host is told LPAD1030 all the
same, since it can't see the context of the application that will use it; `LaunchPadApiRequireJsonContext=false` in the library turns that off.

`System.Text.Json` warns (SYSLIB1227) about a union whose cases all have the same JSON shape in the project whose JSON context declares it,
as it couldn't tell them apart when reading. An event is only written here, so the warning can be turned off on the union. A client can't tell the cases
apart either: list the cases as events of their own when it has to.

## Diagnostics

| ID       | Reported when                                                                                        |
| -------- | ---------------------------------------------------------------------------------------------------- |
| LPAD4001 | an event host is not a top-level static partial class; the code fix makes it one                     |
| LPAD4002 | the project doesn't reference the package of the host's transport                                    |
| LPAD4003 | a host lists an event twice                                                                          |
| LPAD4004 | an event's name has other characters than letters, digits, `.`, `_` and `-`, or is `open` or `error` |
| LPAD4005 | two events of a host have the same name                                                              |
| LPAD4006 | a listed type can't be an event, such as an array or a type the host can't name                      |
| LPAD4007 | a version is not a number like `2.1` or a date like `2024-12-01`, with or without a status (`-beta`) |
| LPAD4008 | two hosts have the same route                                                                        |
| LPAD4009 | a host lists no event, or a class lists events without `[EventHost]` (a warning)                     |
| LPAD4010 | a host allows anonymous clients and asks for authorization                                           |
| LPAD4020 | two events of a SignalR host have names that differ only in case                                     |
