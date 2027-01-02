---
title: Integration packages
description: An integration package adds LaunchPad support for one third-party technology on one surface. The SDK adds them from a project's direct references.
---

An **integration package** adds LaunchPad support for one third-party technology on one surface. NodaTime has one package for
the clock and serialization, `Rocket.Surgery.LaunchPad.NodaTime`, and one for each library it works with:
`Rocket.Surgery.LaunchPad.NodaTime.HotChocolate` and `Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake`. One technology usually
has several.

Each package exports the [Joints](../joints/) for its pair of technologies and depends on both. Nothing in it is optional, so
a package is tested, versioned and found like any other. The alternative, one package per technology that ships its integrations
as templates, was rejected for that reason (see
[ADR 0002](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/main/docs/adr/0002-package-per-integration.md)). The cost is many
small packages, which the [LaunchPad SDK](../launchpad-sdk/) chooses for you.

The types of a package are in the namespace of its ID, or one below it, its joints included. The `LaunchPadValidator` component of
`Rocket.Surgery.LaunchPad.Validation.Blazor` is in the namespace `Rocket.Surgery.LaunchPad.Validation.Blazor`, so a `using` says which
package a type comes from. There are two exceptions:

- `Rocket.Surgery.LaunchPad.Events`, `Rocket.Surgery.LaunchPad.Events.Producers` and `Rocket.Surgery.LaunchPad.Events.Consumers`
  share the namespace `Rocket.Surgery.LaunchPad.Events`, as an application uses their types together.
- `Rocket.Surgery.LaunchPad.Foundation` holds what several packages build on in the namespace of its feature:
  `Rocket.Surgery.LaunchPad.Validation` for validation, and `Rocket.Surgery.LaunchPad.EntityFramework` for the options of a `DbContext` in its
  migrations.

## The packages the SDK chooses

| The project references                                       | The SDK adds                                                                                                                                               |
| ------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------- |
| a [host model](../host-models/)                              | `Rocket.Surgery.LaunchPad.Hosting`                                                                                                                         |
| the `WebApplication` host model                              | `Rocket.Surgery.LaunchPad.AspNetCore`, `.OpenApi`, `.Scalar`, and `.AspNetCore.Mvc` unless `PublishAot` or `IsAotCompatible`                               |
| `.AspNetCore` or `.AspNetCore.Mvc` of LaunchPad, elsewhere   | `.OpenApi`, so that the operations of its hosts are in the [OpenAPI documents](../../guides/api-generators/#openapi-documents)                             |
| `NodaTime`                                                   | `.NodaTime`, and `.NodaTime.HotChocolate` / `.NodaTime.StrawberryShake` with those libraries                                                               |
| `NetTopologySuite`                                           | `.Spatial`, and `.Spatial.StrawberryShake` with StrawberryShake                                                                                            |
| LaunchPad's validation (always)                              | the Validation ASP.NET Core, gRPC, HotChocolate and Blazor packages with those                                                                             |
| `HotChocolate`                                               | `.HotChocolate`                                                                                                                                            |
| `StrawberryShake`                                            | `.StrawberryShake`                                                                                                                                         |
| `Grpc.AspNetCore`                                            | `.Grpc`                                                                                                                                                    |
| `Azure.Messaging.ServiceBus`                                 | `.Events.Producers.AzureServiceBus` and its outbox, and beside `Keryx` what receives and its inbox, in an ASP.NET Core application (see [Events](#events)) |
| an event transport of LaunchPad                              | `.Events.AsyncApi` (see [Events](#events))                                                                                                                 |
| `.Authorization` or `.Authorization.AspNetCore` of LaunchPad | in an ASP.NET Core application `.Authorization.AspNetCore`, and `.Authorization.HotChocolate` with HotChocolate ([access rules](../authorization/))        |

LaunchPad has [validation of its own](../validation/), in `Rocket.Surgery.LaunchPad.Foundation`, and a validation failure is an error
case of the response. Foundation writes a validation behavior into each application that uses Keryx, LaunchPad's mediator. The
behavior checks each request that has rules before the handler runs and answers one that fails with the `UnprocessableEntity` case of
its response (see [validation](../../guides/api-generators/#validation)). Each transport answers that case in its own error shape, as it
does any error case, so no transport needs a package to report those failures. For a response without that case, which LPAD1045 reports, the
behavior throws `ValidationFailedException`. The Validation packages do the rest:
`Rocket.Surgery.LaunchPad.Validation.Blazor` validates forms, and each of the four answers a `ValidationFailedException`, that of the behavior or one of your own (`ThrowIfInvalid()`), in its
transport's error shape. The SDK adds the Blazor package to a Blazor WebAssembly application and to a project that references
`Microsoft.AspNetCore.Components.Web`. A Blazor Server application references it itself: it gets Blazor from the shared framework,
which is no package reference for the SDK to detect.

### Events

These packages carry the [events](../events/) of an application's event hosts, and describe them. None sends, stores or serves anything until
the project, or a library it uses, declares an event host.

| The project has                                                                                                                                                                                                                                                                      | The SDK adds                                                | Left out by                                                                                                        |
| ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| `Azure.Messaging.ServiceBus`, in an ASP.NET Core application                                                                                                                                                                                                                         | `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` | `LaunchPadEnableEventsAzureServiceBus`                                                                             |
| the same, and `Keryx` or `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`                                                                                                                                                                                  | `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus` | `LaunchPadEnableEventsConsumers` or `LaunchPadEnableEventsAzureServiceBus`                                         |
| `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`, added or referenced, and `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.SqlServer` or `Microsoft.EntityFrameworkCore.Sqlite`                                                                   | `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework` | `LaunchPadEnableEventsEntityFramework` or `LaunchPadEnableEventsAzureServiceBus`                                   |
| `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`, added or referenced, or `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`, and one of the same three                                                                                           | `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework` | `LaunchPadEnableEventsEntityFramework`, `LaunchPadEnableEventsConsumers` or `LaunchPadEnableEventsAzureServiceBus` |
| a reference to `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents`, `Rocket.Surgery.LaunchPad.Events.Producers.SignalR`, `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` or `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus`, in any kind of project | `Rocket.Surgery.LaunchPad.Events.AsyncApi`                  | `LaunchPadEnableEventsAsyncApi`, or `LaunchPadEnableEventsAzureServiceBus` for the last two                        |
| `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` added by the first rule, unless `PublishAot` or `IsAotCompatible`                                                                                                                                                        | `Rocket.Surgery.LaunchPad.Events.AsyncApi`                  | `LaunchPadEnableEventsAsyncApi` or `LaunchPadEnableEventsAzureServiceBus`                                          |

- **Reference `Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents` and `Rocket.Surgery.LaunchPad.Events.Producers.SignalR` yourself.** Every ASP.NET Core application has
  server-sent events and SignalR from the shared framework, so no reference tells an application with event hosts from any other. LPAD4002
  says which package is missing.
- **Reference `Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions` and `Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions` yourself too.** Each adds a function to the
  application and turns a background service off there, that of the outbox or that of the inbox, so the SDK never adds them.
- **Reference `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions` yourself too**, in an Azure Functions application that
  [receives events](../events/#receiving-in-azure-functions). It adds a function for each of them. With the provider of
  Entity Framework Core for PostgreSQL, SQL Server or SQLite beside it the SDK adds the inbox,
  `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`. An application that also sends references `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`,
  and gets the outbox for that.
- **An application that only receives, without a database,** sets `Inbox = false` on its event hosts, as the [inbox](../events/#handled-once) needs a `DbContext`. LPAD4040 and LPAD4041 say so.
- **A library that has only handlers of received events** references `Rocket.Surgery.LaunchPad.Events.Consumers` itself, as it has no transport.
- **`Rocket.Surgery.LaunchPad.Events.AsyncApi` needs the ASP.NET Core shared framework**, also in a worker or a library, and in whatever uses that
  library. A worker that references `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` or `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus` therefore needs the ASP.NET Core runtime where it runs, such as
  the `aspnet` container image instead of `runtime`. `LaunchPadEnableEventsAsyncApi=false` avoids that.
- **A worker or a library references `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` to send and `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus` to receive itself.**
  `Azure.Messaging.ServiceBus` doesn't say that there is an event host, and outside ASP.NET Core the packages would change an application that has none: they bring `Rocket.Surgery.LaunchPad.Foundation`, whose
  Joints give every `HttpClient` retries and service discovery. `Rocket.Surgery.LaunchPad.AspNetCore` has brought that to an ASP.NET Core
  application already.
- **`Rocket.Surgery.LaunchPad.Events.AsyncApi` changes one thing without an event host**: an application that writes its OpenAPI documents at build time
  [sets their version in code](../events/#files-written-by-the-build), as `--openapi-version` has no effect with the package.
- **A switch is for one project.** A package that a library references reaches the applications that use the library, so set the switch in the
  library, or in a `Directory.Build.props` for both.
- A Blazor WebAssembly application never gets the documents, as the browser has no ASP.NET Core shared framework.

### NodaTime with HotChocolate and StrawberryShake

`Rocket.Surgery.LaunchPad.NodaTime.HotChocolate` adds HotChocolate 16's own NodaTime scalars (`AddNodaTime()` from
`HotChocolate.Types.NodaTime`), binds `Instant` to the `DateTime` scalar and binds all of these types to comparable filters:

| NodaTime type    | GraphQL scalar  | Format                                                         |
| ---------------- | --------------- | -------------------------------------------------------------- |
| `OffsetDateTime` | `DateTime`      | `2020-01-02T03:04:05.5+01:00`, `Z` for UTC                     |
| `Instant`        | `DateTime`      | written in UTC, `2020-01-02T02:04:05.5Z`; read with any offset |
| `Duration`       | `Duration`      | ISO 8601, `P1DT2H3M4.5S`                                       |
| `LocalDate`      | `LocalDate`     | `2020-01-02`                                                   |
| `LocalDateTime`  | `LocalDateTime` | `2020-01-02T03:04:05.5`                                        |
| `LocalTime`      | `LocalTime`     | `03:04:05.5`                                                   |

An `Instant` is an `OffsetDateTime` at UTC, so it travels as the `DateTime` scalar without losing anything: the package converts
it with `instant.WithOffset(Offset.Zero)` on the way out and `dateTime.ToInstant()` on the way in, so a `DateTime` sent with an
offset arrives as the same instant.

HotChocolate 16 renamed the `OffsetDateTime` scalar to `DateTime` and dropped the others; LaunchPad does not add them back.
`ZonedDateTime`, `OffsetDate`, `OffsetTime`, `Offset`, `Period`, `DateTimeZone` and `IsoDayOfWeek` have no scalar: expose one of
the types above, or bind the type to a scalar yourself with `BindRuntimeType` and a pair of `AddTypeConverter` calls.

`Rocket.Surgery.LaunchPad.NodaTime.StrawberryShake` registers a serializer for each of the five scalars, in the formats above. A
client maps the scalars to the NodaTime types in its `schema.extensions.graphql`, for example
`extend scalar DateTime @serializationType(name: "global::System.String") @runtimeType(name: "global::NodaTime.OffsetDateTime", valueType: true)`.

A file-based app (`dotnet run app.cs`) also gets `Rocket.Surgery.LaunchPad.Foundation` and counts as referencing NodaTime.

An application that references `Microsoft.Extensions.ServiceDiscovery` itself gets `Rocket.Surgery.LaunchPad.Foundation` too, whatever
its host model: a console tool or a worker that calls other services by the names an Aspire AppHost gives them. Foundation's Joints give
every `HttpClient` service discovery and retries, as an ASP.NET Core application has them already.

### OpenTelemetry

OpenTelemetry follows the host model rather than a reference: every application that gets `Rocket.Surgery.LaunchPad.Hosting` gets
its traces, metrics and logs, with the packages that turn on LaunchPad.Hosting's OpenTelemetry joints
(see [templates](../templates/#the-hosting-templates)):

| Package                                        | Host models                                            |
| ---------------------------------------------- | ------------------------------------------------------ |
| `Joinery.Dovetail.OpenTelemetry`               | generic host, ASP.NET Core, Blazor WebAssembly         |
| `OpenTelemetry.Instrumentation.Http`           | generic host, ASP.NET Core, Blazor WebAssembly         |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | generic host, ASP.NET Core, Blazor WebAssembly         |
| `OpenTelemetry.Extensions.Hosting`             | generic host, ASP.NET Core                             |
| `OpenTelemetry.Instrumentation.Runtime`        | generic host, ASP.NET Core                             |
| `OpenTelemetry.Instrumentation.Process`        | generic host, ASP.NET Core                             |
| `OpenTelemetry.Instrumentation.AspNetCore`     | ASP.NET Core                                           |
| `Serilog.Sinks.OpenTelemetry`                  | generic host, ASP.NET Core, when it references Serilog |

The exporters only export once `OTEL_EXPORTER_OTLP_ENDPOINT` is set, as Aspire sets it, so an application run on its own sends
nothing. `LaunchPadEnableOtlpExporter` set to `false` leaves the exporter and Serilog's sink out and keeps the instrumentation;
`LaunchPadEnableOpenTelemetry` set to `false` (or Dovetail's `DovetailEnableOpenTelemetry`) leaves all of it out.

Where the versions of these packages come from depends on how the application manages its package versions:

- With central package management (a `Directory.Packages.props`), they are in `Dovetail.Packages.props`, a file Dovetail's SDK writes
  beside the root `Directory.Packages.props` on the first restore, with the versions LaunchPad pinned when the SDK was packed. Commit
  it: a continuous integration build fails with `DT0020` when an entry is missing. Change a version there, or pin the package in
  `Directory.Packages.props`, which wins. Dovetail's
  [guide](https://rocketsurgeonsguild.github.io/Dovetail/guides/microsoft-sdks/) has the rules and a Renovate preset for the file;
  `DovetailEnableCentralPackageVersions` set to `false` in a `Directory.Build.props` turns it off.
- Otherwise they are the ones LaunchPad pinned when the SDK was packed; set `LaunchPadOpenTelemetryExporterVersion` (and the other
  `LaunchPad*Version` properties of these packages) to choose another, or reference the package yourself.

Each technology can be turned off with its `LaunchPadEnable<Technology>` property, which removes its own package and every
integration package it is part of:

```xml
<PropertyGroup>
  <LaunchPadEnableNodaTime>false</LaunchPadEnableNodaTime>
</PropertyGroup>
```

The properties are `LaunchPadEnableHosting`, `LaunchPadEnableFoundation`, `LaunchPadEnableAspNetCore`, `LaunchPadEnableAspNetCoreMvc` (MVC only; it defaults to
`false` when the project sets `PublishAot` or `IsAotCompatible`), `LaunchPadEnableOpenApi` (OpenAPI, and Scalar with it), `LaunchPadEnableScalar` (serving the OpenAPI documents and their viewer), `LaunchPadEnableNodaTime`,
`LaunchPadEnableNetTopologySuite`, `LaunchPadEnableValidation`, `LaunchPadEnableAuthorization` (the packages for ASP.NET Core and HotChocolate only), `LaunchPadEnableGrpc`, `LaunchPadEnableHotChocolate`,
`LaunchPadEnableStrawberryShake`, `LaunchPadEnableOpenTelemetry` and `LaunchPadEnableOtlpExporter` (the exporter only).

Where LaunchPad also generates code for the technology, the property turns that off too, and what still uses it is an error. See
[turning features off](../launchpad-sdk/#turning-features-off).

## Direct references

A **direct reference** is a package or project reference a project declares itself, as opposed to one it only receives through
another package or project. The SDK and the [templates](../templates/) act on direct references only: a library the project
receives transitively was chosen by whoever referenced it, not by the project, so it adds nothing to the project.

If a technology arrives only transitively and you want its LaunchPad support, reference it directly.
