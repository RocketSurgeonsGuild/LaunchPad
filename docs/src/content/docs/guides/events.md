---
title: Events between two services
description: Declare an event, publish it with the changes it is about, handle it once in another service and push it to a browser, with migrations, retries and one trace.
---

This guide builds two services. **Launch control** launches a rocket and publishes an [event](../../concepts/events/). **Tracking** handles
the event once, saves what it found and pushes it to every browser that is connected.

```text
POST /api/launches ─ launch control ─ outbox ─ Azure Service Bus ─ inbox ─ tracking ─ server-sent events ─ browser
```

The code is that of the samples
[`Sample.Events`](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/main/sample/Sample.Events),
[`Sample.LaunchControl`](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/main/sample/Sample.LaunchControl) and
[`Sample.Tracking`](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/main/sample/Sample.Tracking).
[Events](../../concepts/events/) describes every setting and case; this page is the way through.

You need the .NET 11 SDK, Docker, which runs PostgreSQL and an emulator of Service Bus here, and the [Aspire CLI](https://aspire.dev) to run both services together.
In the snippets, replace the `1.0.0` of the SDKs and packages named `Rocket.Surgery.LaunchPad` with the version you use. The projects are folders side by side:

```text
Sample.Events/          the events
Sample.LaunchControl/   publishes
Sample.Tracking/        receives, and pushes to browsers
AppHost/                runs both
```

## Declare the event

An event is a type in a library both services reference. It references no transport, database or mediator:

```xml title="Sample.Events.csproj"
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk/1.0.0">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Rocket.Surgery.LaunchPad.Foundation" Version="1.0.0" />
  </ItemGroup>
</Project>
```

```csharp title="RocketLaunched.cs"
using Rocket.Surgery.LaunchPad.Events;

namespace Sample.Events;

/// <summary>A rocket has left its pad.</summary>
[Event(Name = "rocket.launched")]
public partial record RocketLaunched(Guid LaunchId, string Rocket, string Pad, DateTimeOffset LaunchedAt);

/// <summary>A ground station has the signal of a rocket.</summary>
[Event(Name = "rocket.tracked")]
public partial record RocketTracked(Guid LaunchId, string Rocket, string Station, DateTimeOffset TrackedAt);
```

`Name` is what other services know the event by, so renaming the type later breaks nobody. `[Event]` also has each service's build write the
[JSON metadata](../json-and-native-aot/#the-generated-json-context) of the type, and makes the type an `IEvent`, which is what can be published and pushed. LaunchPad
writes that into another part of the type, so it has to be `partial`. `[Event]` sends nothing.

## Publish it

Launch control is an ASP.NET Core application. For these references the [LaunchPad SDK](../../concepts/integration-packages/#events) adds
LaunchPad's packages for Service Bus, the outbox and the [AsyncAPI documents](#see-what-is-sent):

```xml title="Sample.LaunchControl.csproj"
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Web/1.0.0">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LaunchPadEnableAspNetCoreMvc>false</LaunchPadEnableAspNetCoreMvc> <!-- no controllers or Razor Pages -->
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Azure.Messaging.ServiceBus" Version="7.21.0" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="11.0.1" PrivateAssets="all" />
    <PackageReference Include="Keryx" Version="0.2.2" />
    <ProjectReference Include="..\Sample.Events\Sample.Events.csproj" />
  </ItemGroup>
</Project>
```

An **event host** lists what the service sends, and over which transport. Nothing else is ever sent:

```csharp title="LaunchEvents.cs"
using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.LaunchControl;

/// <summary>What launch control tells the other services.</summary>
[EventHost(EventTransport.AzureServiceBus)]
[Sends<RocketLaunched>]
public static partial class LaunchEvents;
```

The `DbContext` is an ordinary one. The registration of the event host adds the outbox to its model:

```csharp title="LaunchContext.cs"
using Microsoft.EntityFrameworkCore;

namespace Sample.LaunchControl;

public class LaunchContext(DbContextOptions<LaunchContext> options) : DbContext(options)
{
    public DbSet<Launch> Launches => Set<Launch>();
}

public class Launch
{
    public Guid Id { get; init; }

    public required string Rocket { get; init; }

    public required string Pad { get; init; }

    public required DateTimeOffset LaunchedAt { get; init; }
}
```

The handler publishes the event, **then** saves:

```csharp title="CreateLaunch.cs"
using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Sample.Events;

namespace Sample.LaunchControl;

public static partial class CreateLaunch
{
    /// <summary>Launch a rocket</summary>
    [Validate]
    public sealed record Request([property: NotEmpty] string Rocket, [property: NotEmpty] string Pad) : IRequest<Result>;

    public sealed record Response(Guid Id);

    public readonly union Result(Response, UnprocessableEntity);

    private static async ValueTask<Result> Handle(
        Request request,
        LaunchContext context,
        IEventPublisher events,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var launch = new Launch { Id = Guid.CreateVersion7(), Rocket = request.Rocket, Pad = request.Pad, LaunchedAt = time.GetUtcNow() };
        context.Launches.Add(launch);
        // Published before the save: the event is a row of the outbox, and is committed with the launch or not at all.
        await events.PublishAsync(new RocketLaunched(launch.Id, launch.Rocket, launch.Pad, launch.LaunchedAt), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return new Response(launch.Id);
    }
}

[Operation<CreateLaunch.Request>]
internal static partial class LaunchesEndpoints;
```

`PublishAsync` only adds a row to the `DbContext`. If you save first and forget to save again, the event is lost with the scope, and a warning in the
log says so.

The request and response are declared in the application itself, so they need a [JSON context of its own](../json-and-native-aot/#chaining-a-context-of-your-own).
LPAD1030 names a type the context leaves out. It can't see whether `Program.cs` registers the context, as it does [below](#start-launch-control):

```csharp title="LaunchControlJsonContext.cs"
using System.Text.Json.Serialization;

namespace Sample.LaunchControl;

[JsonSerializable(typeof(CreateLaunch.Request), TypeInfoPropertyName = "CreateLaunchRequest")]
[JsonSerializable(typeof(CreateLaunch.Response), TypeInfoPropertyName = "CreateLaunchResponse")]
internal sealed partial class LaunchControlJsonContext : JsonSerializerContext;
```

### Start launch control

`Program.cs` registers the database, says where Service Bus is, and maps the operation. A [Joint](../../concepts/joints/) registers the event host:

```csharp title="Program.cs"
using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.LaunchControl;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<LaunchContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("launches")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(LaunchControlJsonContext.Default);

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();

app.MapLaunchesEndpoints();
app.MapLaunchPadHealthChecks();

// The migrations go here: see below.

await app.RunAsync();
```

The settings come from the configuration, so a deployment names its namespace and the AppHost [below](#run-both) the emulator. In Azure, set
`FullyQualifiedNamespace` there and a `Credential` in code. LaunchPad [creates no topics](../../concepts/events/#topics): what deploys the namespace, such as Bicep,
Terraform or Pulumi, creates the topic `rocket.launched` and its subscription `tracking`, and the AppHost does for the emulator.

## Handle it once

Tracking is an ASP.NET Core application too. The SDK can't tell that an application pushes to browsers, so the project names that package itself:

```xml title="Sample.Tracking.csproj"
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Web/1.0.0">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LaunchPadEnableAspNetCoreMvc>false</LaunchPadEnableAspNetCoreMvc>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Azure.Messaging.ServiceBus" Version="7.21.0" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="11.0.1" PrivateAssets="all" />
    <PackageReference Include="Keryx" Version="0.2.2" />
    <PackageReference Include="Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents" Version="1.0.0" />
    <ProjectReference Include="..\Sample.Events\Sample.Events.csproj" />
  </ItemGroup>
</Project>
```

Its event host names the event and the **subscription** it is read from:

```csharp title="LaunchReceipts.cs"
using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.Tracking;

/// <summary>What the ground stations hear from the other services.</summary>
[EventHost(EventTransport.AzureServiceBus, Subscription = "tracking")]
[Receives<RocketLaunched>]
public static partial class LaunchReceipts;
```

It saves what it tracks in a database of its own, and knows two ground stations:

```csharp title="TrackingContext.cs"
using Microsoft.EntityFrameworkCore;

namespace Sample.Tracking;

public class TrackingContext(DbContextOptions<TrackingContext> options) : DbContext(options)
{
    public DbSet<Track> Tracks => Set<Track>();
}

public class Track
{
    public Guid Id { get; init; }

    public required Guid LaunchId { get; init; }

    public required string Rocket { get; init; }

    public required string Station { get; init; }

    public required DateTimeOffset TrackedAt { get; init; }
}

/// <param name="Name">The name of the station.</param>
/// <param name="Horizon">How long a rocket flies before the station can see it.</param>
internal sealed record GroundStation(string Name, TimeSpan Horizon)
{
    private static readonly Dictionary<string, GroundStation> _byPad = new(StringComparer.OrdinalIgnoreCase)
    {
        ["39A"] = new("Merritt Island", TimeSpan.Zero),
        ["4E"] = new("Dongara", TimeSpan.FromSeconds(5)),
    };

    public static GroundStation? ForPad(string pad) => _byPad.GetValueOrDefault(pad);
}
```

The handler is that of a request derived from `Received<TEvent>`. It answers what becomes of the event:

```csharp title="OnRocketLaunched.cs"
using Keryx;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Sample.Events;

namespace Sample.Tracking;

public static partial class OnRocketLaunched
{
    public sealed record Message(RocketLaunched Event) : Received<RocketLaunched>(Event);

    // An event that breaks a rule goes to the dead-letter queue, and the handler never sees it.
    private static void Validate(IValidationBuilder<RocketLaunched> v) => v.Ensure(x => x.Rocket).NotEmpty();

    // The inbox has begun a transaction when this runs, and commits it when the answer is Done.
    private static async ValueTask<Outcome> Handle(
        Message message,
        TrackingContext context,
        IEventPusher clients,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var launch = message.Event;
        // No later delivery would change this, so the event goes to the dead-letter queue at once.
        if (GroundStation.ForPad(launch.Pad) is not { } station) return new Reject("UnknownPad") { Description = $"No ground station tracks pad {launch.Pad}." };

        var now = time.GetUtcNow();
        var wait = launch.LaunchedAt + station.Horizon - now;
        if (wait > TimeSpan.Zero) return new Retry(wait) { Reason = $"{launch.Rocket} is still below the horizon of {station.Name}." };

        context.Tracks.Add(new() { Id = Guid.CreateVersion7(), LaunchId = launch.LaunchId, Rocket = launch.Rocket, Station = station.Name, TrackedAt = now });
        await context.SaveChangesAsync(cancellationToken);
        // Browsers get it now, just before the inbox commits. Should that fail, the launch is delivered again and they hear of it twice.
        await clients.PushAsync(new RocketTracked(launch.LaunchId, launch.Rocket, station.Name, now), cancellationToken);
        return new Done();
    }
}
```

| The handler answers   | What becomes of the event                                                                                                        |
| --------------------- | -------------------------------------------------------------------------------------------------------------------------------- |
| `Done`                | The inbox records it with the handler's changes, and it leaves the subscription.                                                 |
| `Retry`               | Everything the handler saved is rolled back, and it is delivered again after the delay, or after a growing one if you name none. |
| `Reject`              | Everything is rolled back, and it goes to the subscription's dead-letter queue with the reason.                                  |
| nothing, as it throws | The same as `Retry`, and the exception is logged. One that says a caller was refused is the same as `Reject`.                    |

A subscription allows ten deliveries by default. After the last one Service Bus moves the event to the dead-letter queue itself, so an event is never
dropped without a trace. [Retries](../../concepts/events/#retries) has the delays and what waiting costs.

## Push it to a browser

The handler calls `IEventPusher`, which gives an event to whoever is connected, at once. It has nothing to do with `IEventPublisher` and its outbox.

A second event host lists what browsers get. A host over server-sent events asks for an authenticated user, unless it says otherwise:

```csharp title="TrackingEvents.cs"
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

using Sample.Events;

namespace Sample.Tracking;

/// <summary>What the ground stations tell whoever has the tracking page open.</summary>
[EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
[Sends<RocketTracked>(Audience = ApiAudience.Public, Version = "1.0")]
public static partial class TrackingEvents;
```

A browser gets only the events pushed while it is connected, so the page needs an operation that says what there is already:

```csharp title="ListTracks.cs"
using System.Text.Json.Serialization;

using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Api;

using Sample.Events;

namespace Sample.Tracking;

public static partial class ListTracks
{
    /// <summary>The rockets the ground stations follow, the last twenty</summary>
    public sealed record Request : IRequest<IReadOnlyList<RocketTracked>>;

    private static async ValueTask<IReadOnlyList<RocketTracked>> Handle(Request request, TrackingContext context, CancellationToken cancellationToken) =>
        await context.Tracks
                     .OrderByDescending(track => track.TrackedAt)
                     .Take(20)
                     .Select(track => new RocketTracked(track.LaunchId, track.Rocket, track.Station, track.TrackedAt))
                     .ToListAsync(cancellationToken);
}

[Operation<ListTracks.Request>]
internal static partial class TracksEndpoints;

[JsonSerializable(typeof(IReadOnlyList<RocketTracked>))]
internal sealed partial class TrackingJsonContext : JsonSerializerContext;
```

`Program.cs` serves the page and maps both the operation and the event host:

```csharp title="Program.cs"
using Microsoft.EntityFrameworkCore;
using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Tracking;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TrackingContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("tracking")));
builder.Services.Configure<AzureServiceBusOptions>(builder.Configuration.GetSection("AzureServiceBus"));
builder.Services.AddJsonTypeInfoResolver(TrackingJsonContext.Default);

var app = await builder.ConfigureDovetail();
app.UseExceptionHandler();

app.UseFileServer(); // wwwroot/index.html
app.MapTracksEndpoints();
app.MapTrackingEvents(); // GET /events/tracking
app.MapLaunchPadHealthChecks();

// The migrations go here: see below.

await app.RunAsync();
```

The page connects first, and reads the list each time it has connected. In that order nothing falls between the two:

```html title="wwwroot/index.html"
<!doctype html>
<title>Rockets in sight</title>
<ul id="tracks"></ul>
<script type="module">
    const shown = new Set();

    function show(track) {
        // The list and a push can both have a launch.
        if (shown.has(track.launchId)) return;
        shown.add(track.launchId);
        const item = document.createElement('li');
        item.textContent = `${track.rocket}: ${track.station}`;
        document.getElementById('tracks').prepend(item);
    }

    const events = new EventSource('/events/tracking');
    events.addEventListener('rocket.tracked', (message) => show(JSON.parse(message.data)));
    events.addEventListener('open', async () => {
        const response = await fetch('/api/tracks');
        for (const track of (await response.json()).reverse()) show(track);
    });
</script>
```

[SignalR](../../concepts/events/#signalr) instead takes another package, `EventTransport.SignalR` on the host and SignalR's client in the page.
The handler stays as it is.

## Migrations

The outbox is two tables in the `DbContext` of an application that sends, and the inbox one in that of an application that receives, so they are in its migrations. `dotnet ef` needs no
`IDesignTimeDbContextFactory`: it takes the `DbContext` from the application, with the tables. Run this in the folder of each service:

```bash
dotnet tool install --global dotnet-ef
```

```bash
dotnet ef migrations add Initial
```

The migration creates `LaunchPadOutbox` and `LaunchPadOutboxLease` beside your own table, and `LaunchPadInbox` in the service that receives. Add one again after an update of LaunchPad that
changes them; `dotnet ef migrations has-pending-model-changes` tells.

In production, apply migrations when you deploy, before the new version starts, and not from each instance. For development, do it in each service's `Program.cs`, before `RunAsync()`:

```csharp title="Program.cs"
// using System.Reflection;
if (app.Environment.IsDevelopment() && Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<LaunchContext>().Database; // TrackingContext in tracking
    await database.MigrateAsync();
}
```

`GetDocument.Insider` is the program while a build runs the application only to [write its documents](../../concepts/events/#files-written-by-the-build),
where there is no database.

## Run both

An [Aspire](https://aspire.dev) AppHost starts the containers and both services. [Floci](https://floci.io/floci-az/) is the emulator of Service Bus. It gets the
Docker socket because it starts the broker in a container of its own:

```xml title="AppHost.csproj"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Aspire.Hosting.AppHost" Version="17.0.2" />
    <PackageReference Include="Aspire.Hosting.Dotnet" Version="17.0.2" />
    <PackageReference Include="Aspire.Hosting.PostgreSQL" Version="17.0.2" />
    <PackageReference Include="CommunityToolkit.Aspire.Hosting.Floci" Version="17.0.0" />
    <PackageReference Include="Azure.Messaging.ServiceBus" Version="7.21.0" /> <!-- creates the topic -->
    <PackageReference Include="YamlDotNet" Version="18.1.2" /> <!-- Aspire's own version has a known vulnerability -->
  </ItemGroup>
</Project>
```

```csharp title="AppHost.cs"
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Dotnet;
using Azure.Messaging.ServiceBus.Administration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var azure = builder.AddFlociAzure("azure").WithImageTag("0.20.0").WithDockerSocket();
var serviceBus = azure.WithServiceBus("service-bus");
// Both services wait until this is done: a topic drops what it gets before it has a subscription.
serviceBus.OnResourceReady((_, _, cancellationToken) => CreateTopics(cancellationToken));

AddService("tracking", "../Sample.Tracking/Sample.Tracking.csproj", "tracking");
AddService("launch-control", "../Sample.LaunchControl/Sample.LaunchControl.csproj", "launches");

builder.Build().Run();

// What Bicep, Terraform or Pulumi does for a real namespace.
async Task CreateTopics(CancellationToken cancellationToken)
{
    // The emulator manages its topics on another port than its broker.
    var address = await azure.Resource.PrimaryEndpoint.Property(EndpointProperty.HostAndPort).GetValueAsync(cancellationToken);
    var administration = new ServiceBusAdministrationClient(
        $"Endpoint=sb://{address};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=devkey;UseDevelopmentEmulator=true;"
    );
    // They are there already when the emulator was only started again.
    if (!await administration.TopicExistsAsync("rocket.launched", cancellationToken))
        await administration.CreateTopicAsync("rocket.launched", cancellationToken);
    if (!await administration.SubscriptionExistsAsync("rocket.launched", "tracking", cancellationToken))
        await administration.CreateSubscriptionAsync("rocket.launched", "tracking", cancellationToken);
}

IResourceBuilder<DotnetProjectResource> AddService(string name, string project, string database)
{
    var data = postgres.AddDatabase($"{database}-db", database);
    return builder.AddDotnetProject(name, project, options => options.ExcludeLaunchProfile = true)
                  .WithHttpEndpoint()
                  .WithHttpHealthCheck("/health")
                  .WithEnvironment("ASPNETCORE_ENVIRONMENT", builder.Environment.EnvironmentName)
                  .WithReference(data, database) // ConnectionStrings__launches, ConnectionStrings__tracking
                  .WithEnvironment("AzureServiceBus__ConnectionString", serviceBus)
                  .WaitFor(data)
                  .WaitFor(serviceBus);
}
```

The AppHost needs a launch profile that says this is development. Without one it runs as production, the services with it, and neither
[applies its migrations](#migrations): they start, and every request fails as there are no tables.

```json title="Properties/launchSettings.json"
{
    "profiles": {
        "AppHost": {
            "commandName": "Project",
            "environmentVariables": {
                "DOTNET_ENVIRONMENT": "Development"
            }
        }
    }
}
```

Start it in the folder of the AppHost:

```bash
aspire run
```

Open the address of `tracking` from the dashboard, then launch a rocket at the address of `launch-control`:

```bash
curl -X POST http://localhost:PORT/api/launches -H 'Content-Type: application/json' -d '{"rocket":"Saturn V","pad":"39A"}'
```

The rocket appears on the page. One from pad `4E` takes five seconds, and one from any other pad never appears: `tracking` logs that it was rejected.

In the LaunchPad repository, `aspire run` starts the same with the other samples. There `launch-control` has commands in the dashboard that launch rockets, and one that
sends the same event twice.

### See what is sent

`/scalar` on each service shows its documents. It opens on `v1`, which is empty here, as it lists only endpoints written by hand. Choose another at the top left:

- `internal` has the operations of the service.
- `internal events` has the topic, and on `tracking` the subscription. It is an [AsyncAPI document](../../concepts/events/#asyncapi-documents).
- `public-v1 events`, on `tracking` only, has what a browser gets.

The descriptions come from the XML documentation of the events and event hosts, in projects that set `GenerateDocumentationFile`.

### Follow one launch

In the dashboard, open **Traces** and choose a `POST /api/launches`. It is one trace, through both services and the broker:

```text
POST /api/launches              launch-control
  publish RocketLaunched        launch-control
    send rocket.launched        launch-control, from the outbox
    process rocket.launched     tracking, one for each delivery
      push RocketTracked        tracking
        send rocket.tracked     tracking, to the browsers
```

The dashboard shows the spans that send and process under names of its own: `MSG servicebus rocket.launched` for both of Service Bus, one in each service, and `MSG server_sent_events TrackingEvents` for the push. A `process` span has the outcome in
`launchpad.event.outcome`, and `launchpad.event.repeated` where the inbox skipped a repeat. The browser's end isn't in the trace, as server-sent events have no place for
it; the `id` of an event there is `messaging.message.id` on the spans. An application without Joints
[adds the activity source](../../concepts/events/#tracing) and [the meter](../../concepts/events/#metrics-and-health) itself.

## Test a handler

A test needs no broker. `EventReceiver` hands an event to its handler as a delivery does: it reads the JSON, opens a service scope, and the validation, the
inbox and the handler run:

```csharp
var receiver = EventReceiver.Create<RocketLaunched, OnRocketLaunched.Message>(
    app.Services,
    "rocket.launched",
    (launched, incoming) => new(launched) { Id = incoming.Id, Subscription = "tracking" }
);

var outcome = await receiver.ReceiveAsync(
    new() { Id = "1", Name = "rocket.launched", Content = JsonSerializer.SerializeToUtf8Bytes(launched, TrackingJsonContext.Default.RocketLaunched) },
    cancellationToken
);
```

- **The outcome is what the broker would be told**: `Done`, `Retry` or `Reject` with its reason. An exception of the handler is thrown, and a broker would
  deliver the event again. One that says a caller was refused is a `Reject`.
- **The same `Id` twice is a repeat**, so the inbox lets the handler run once. Give each event of a test its own.
- **Give it events of your own only.** The handler runs as the [service its request names](../../concepts/events/#who-a-handler-is), so never call it with what a
  user sent.
- **Don't send the request yourself.** It would skip reading the event and the scope of its own, and an application with
  [access rules](../../concepts/authorization/) refuses a received event that wasn't delivered.

## What is promised, and what isn't

**The outbox** promises that an event is sent if its changes are committed, and never if they aren't.

- It is sent **at least once**. A process that dies between sending an event and deleting its row leaves it to be sent again, with the same ID.
- **The order isn't promised**, not even for the events of one topic.
- An event Service Bus **refuses**, such as one too large for its topic, stays in the table with the reason for 30 days, and the others go on. [Send it again](../../concepts/events/#refused-events) once it can be taken.
- It ends at Service Bus. A topic without a subscription drops what it gets.

**The inbox** promises that the changes a handler saves in its `DbContext` are committed once for each event, however often and however many at a time it is delivered.

- **Only that `DbContext`.** An e-mail or a request to another service happens again when the handler runs again. Publish an event from the handler
  and do it there, or pass the event's `Id` along as an [idempotency key](../api-generators/#idempotency).
- **The transaction is the inbox's.** The handler saves before it answers `Done`, and doesn't commit or roll back itself. Changes it leaves unsaved fail the delivery.
- **For seven days**, or as long as `InboxOptions.Retention` says.
- **Events are told apart by their `Source` and `Id`.** A sender without LaunchPad has to give a repeat the same ones.

**A push to clients** promises less, on purpose: it happens when `PushAsync` is called, to who is connected then.

- It waits for no transaction and can't be taken back, so push after the save.
- A process that dies before the push pushes nothing, and nothing is replayed. That is why the page reads the list.
- Only clients connected to the **instance** that pushed get the event. Between several, SignalR can use a
  [backplane](../../concepts/events/#several-instances); server-sent events have none.
- In a handler of a received event the inbox commits after the handler, so a push is ahead of it. A browser can hear of a launch twice, or of one whose commit
  failed and that is tracked only at the next delivery.

## Changing an event

The services are deployed one at a time, and events wait in outboxes, subscriptions and dead-letter queues, so both sides meet old and new events for a while.

- **Add members, and make them optional** for those who read them. Don't rename or remove one that is read somewhere.
- **For a change that breaks readers, declare a second event** with a name of its own, such as `rocket.launched.v2`, and publish both until nobody receives the first.
  Mark the first `[Obsolete]`, and its document says so.
- **`Version` on `[Sends<T>]` names the AsyncAPI document**, and changes neither the topic nor the address. It tells readers which contract they look at.
- **Renaming an event or an event host's class leaves unsent rows behind** in the outbox. Let it empty first.

## Where it runs

- **Databases.** The outbox and the inbox work on any relational database of Entity Framework Core, and are tested on PostgreSQL, SQL Server and SQLite. For one of these, change the
  provider's package and `UseNpgsql`, and make the migrations with it. [SQL Server](../../concepts/events/#sql-server) needs read committed snapshot isolation, and
  [SQLite](../../concepts/events/#sqlite) has one writer at a time, so every other write waits while a handler runs. For another database, also reference
  `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` to send and `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework` to receive, and try it out first: the [check at startup](../../concepts/events/#the-database) finds only part of what can go wrong.
- **Azure Functions.** An application there receives through Service Bus triggers with `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`, and the event hosts and handlers
  stay as they are here. `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions` sends an outbox on a timer. Read
  [Receiving in Azure Functions](../../concepts/events/#receiving-in-azure-functions) first: one setting there keeps events out of the dead-letter queue.
- **Native AOT.** Event hosts over server-sent events and SignalR, and the AsyncAPI documents, work. The outbox and the inbox don't, as Entity Framework Core doesn't, so neither do the two
  services of this guide. A service that only receives does with `Inbox = false` on its event host; its handlers then have to be safe to run twice.
- **Authorization.** Who may connect to an event host is said with its own [settings](../../concepts/events/#who-receives-an-event), or with the access rules of
  [`Rocket.Surgery.LaunchPad.Authorization`](../../concepts/authorization/#event-hosts). With that package the handler of a received event
  [names the service it works as](../../concepts/events/#who-a-handler-is).
