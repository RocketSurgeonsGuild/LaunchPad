---
title: Getting Started
description: Build an application with the LaunchPad SDK, from an empty project to one that applies LaunchPad's Joints.
---

An application uses LaunchPad through a [LaunchPad SDK](../concepts/launchpad-sdk/). It names the SDK once, in place of the
Microsoft SDK it would otherwise name, and the SDK adds
the LaunchPad and Dovetail packages that match the project: its [host model](../concepts/host-models/) and the libraries it
references directly.

LaunchPad requires .NET 11 or later: the project targets `net11.0` (or a later framework) and builds with the .NET 11 SDK or
later. On an older framework the SDK stops with `LPADSDK0001`, which names the minimum.

In the snippets, replace `1.0.0` with the version of LaunchPad you use. [Which SDK do I use](../concepts/launchpad-sdk/#which-sdk-do-i-use)
lists an SDK for each Microsoft SDK.

## A worker or console application

Use `Rocket.Surgery.LaunchPad.Sdk.Worker`, which is `Microsoft.NET.Sdk.Worker` with LaunchPad, as the project's SDK:

```xml
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Worker/1.0.0">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.Hosting" Version="11.0.0" />
  </ItemGroup>
</Project>
```

and build the host with `ConfigureDovetail()`, which applies every [Joint](../concepts/joints/) the application imports:

```csharp
using var host = await Host.CreateApplicationBuilder(args).ConfigureDovetail();
await host.RunAsync();
```

`ConfigureDovetail()` is generated into the project's root namespace, so add a `using` for it if `Program.cs` is in another one.

The SDK finds a generic host (`HostApplication`) and adds `Joinery.Dovetail.Hosting`, which generates `ConfigureDovetail()`, and
`Rocket.Surgery.LaunchPad.Hosting`, whose [templates](../concepts/templates/) bring health checks, logging and telemetry Joints
when their libraries are referenced.

A project that keeps `Microsoft.NET.Sdk` names `<Sdk Name="Rocket.Surgery.LaunchPad.Sdk" Version="1.0.0" />` next to it
instead, and gets the same. For a command line application, use the console SDK: [Console applications](./console-apps/).

## An ASP.NET Core application

`Rocket.Surgery.LaunchPad.Sdk.Web` is `Microsoft.NET.Sdk.Web` with LaunchPad. It gives the `WebApplication` host model, which
also gets `Rocket.Surgery.LaunchPad.AspNetCore`:

```xml
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk.Web/1.0.0">
</Project>
```

```csharp
using Rocket.Surgery.LaunchPad.AspNetCore;

var app = await WebApplication.CreateBuilder(args).ConfigureDovetail();
app.MapLaunchPadHealthChecks();
await app.RunAsync();
```

ASP.NET Core has the health checks in its shared framework, so they need no other reference. `MapLaunchPadHealthChecks()` maps
`/health`, `/health/live` and `/health/ready`, which can move to a port of their own: [Health checks](./health-checks/).

### HTTP clients

LaunchPad adds the [standard resilience handler](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) of
`Microsoft.Extensions.Http.Resilience` to every client `IHttpClientFactory` makes, with its timeouts, rate limiter and circuit breaker. It
sends a request again only when its method is safe to send twice: GET, HEAD, OPTIONS, TRACE or QUERY. A POST, PUT, PATCH or DELETE is sent
once, since one that timed out may have been handled. So is a gRPC call, which is a POST: set a
[retry policy](https://learn.microsoft.com/aspnet/core/grpc/retries) on the gRPC client for the methods that can be repeated.

Where the server handles a repeated request once, for example by an
[idempotency key](./api-generators/#idempotency), let the client that calls it retry every method:

```csharp
using Rocket.Surgery.LaunchPad.Foundation;

builder.Services.AddHttpClient("payments").RetryUnsafeMethods();
```

`services.Configure<LaunchPadHttpClientOptions>(options => options.RetryUnsafeMethods = true)` does it for every client, and
`RetryUnsafeMethods(false)` leaves one out. A client that needs a handler of its own takes LaunchPad's off first, or it has both:
`RemoveAllResilienceHandlers().AddStandardResilienceHandler(...)`.

### Request logging

`app.UseLaunchPadRequestLogging()` writes one Serilog event for each request, with its method, path, status and duration, the host, protocol
and scheme, the content type of the response and the endpoint that answered. It needs a Serilog logger: reference Serilog and
[a sink](./choosing-packages/#logging-and-telemetry-sinks).

It leaves out the query string, which can hold a secret: SignalR's clients, for one, send their
[access token](../concepts/events/#signalr) in it. Where no client sends such a value, set `IncludeQueryString` and the event gets the whole
query string as its `QueryString` property:

```json
{
    "LaunchPad": {
        "RequestLogging": {
            "IncludeQueryString": true
        }
    }
}
```

or `services.Configure<LaunchPadRequestLoggingOptions>(options => options.IncludeQueryString = true)` in code.

ASP.NET Core has a log of its own that names the query string of each request, at the level `Information` of the category
`Microsoft.AspNetCore.Hosting.Diagnostics`. To leave it out there too, set the category to `Warning` where the application's levels are read
from. With Serilog that is its own section, and `Logging:LogLevel` has no effect:

```json
{
    "Serilog": {
        "MinimumLevel": {
            "Override": {
                "Microsoft.AspNetCore.Hosting.Diagnostics": "Warning"
            }
        }
    }
}
```

## Every project in a repository

Apply the SDK once in `Directory.Build.props`:

```xml
<Project Sdk="Rocket.Surgery.LaunchPad.Sdk">
</Project>
```

and pin its version in `global.json`:

```json
{
    "msbuild-sdks": {
        "Rocket.Surgery.LaunchPad.Sdk": "1.0.0"
    }
}
```

Libraries get nothing from the SDK until they reference a technology LaunchPad has a package for: a library has no host model.
A web project below that file can still name `Rocket.Surgery.LaunchPad.Sdk.Web` as its SDK: it doesn't apply LaunchPad a second
time.

## A file-based app

A single `.cs` file run with `dotnet run app.cs` names the SDK with a directive and needs no `#:package` for LaunchPad:

```csharp
#:sdk Rocket.Surgery.LaunchPad.Sdk@1.0.0
#:property RootNamespace=MyApp

using MyApp;

using var host = await Host.CreateApplicationBuilder(args).ConfigureDovetail();
await host.RunAsync();
```

It gets the generic host, `Rocket.Surgery.LaunchPad.Foundation`, `Hosting` and `NodaTime`, and Dovetail's Serilog and
OpenTelemetry packages. `RootNamespace` names the namespace `ConfigureDovetail()` is generated in; a file-based app would
otherwise take it from the file name.

## Next

- [Choosing integration packages](./choosing-packages/): what the SDK adds for each technology, and how to turn one off.
- [Writing a Joint](./writing-a-joint/): add wiring of your own.
- [Health checks](./health-checks/): the health report, liveness and readiness endpoints, and the health port.
- [Events between two services](./events/): publish an event with the changes it is about, handle it once in another service and push it to a browser.
- [Console applications](./console-apps/): commands on ConsoleAppFramework with `Rocket.Surgery.LaunchPad.Sdk.Console`.
- The [samples](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/main/sample/Sample.Sdk) consume LaunchPad only through the
  SDK, the way an application outside the repository does.
