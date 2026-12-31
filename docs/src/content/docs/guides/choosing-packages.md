---
title: Choosing integration packages
description: Turn on LaunchPad support for a technology by referencing it, see what the SDK added, and opt a project out.
---

With the [LaunchPad SDK](../../concepts/launchpad-sdk/) a project turns on LaunchPad support for a technology by referencing the
technology itself. There is no LaunchPad package to look up: the SDK adds the
[integration packages](../../concepts/integration-packages/) that match.

## Turning a technology on

Reference the library directly from the project that uses it:

```xml
<ItemGroup>
  <PackageReference Include="NodaTime" Version="3.3.7" />
  <PackageReference Include="HotChocolate.AspNetCore" Version="16.7.5" />
</ItemGroup>
```

This project gets `Rocket.Surgery.LaunchPad.NodaTime`, `Rocket.Surgery.LaunchPad.HotChocolate` and, because it has both,
`Rocket.Surgery.LaunchPad.NodaTime.HotChocolate`. The table of what each technology adds is in
[Integration packages](../../concepts/integration-packages/#the-packages-the-sdk-chooses).

Only [direct references](../../concepts/integration-packages/#direct-references) count. If NodaTime reaches the project only
through another library, the project gets no NodaTime package; reference NodaTime itself to get one.

Server-sent events and SignalR are part of ASP.NET Core, so there is no library to reference for them. An application that declares an
[event host](../../concepts/events/) over one of them references LaunchPad's package for it itself:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents" Version="1.0.0" />
<PackageReference Include="Rocket.Surgery.LaunchPad.Events.Producers.SignalR" Version="1.0.0" />
```

In an ASP.NET Core application, an event host over [Azure Service Bus](../../concepts/events/#azure-service-bus) follows the libraries it uses:

```xml
<PackageReference Include="Azure.Messaging.ServiceBus" Version="7.21.0" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
```

The first adds `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus`, which sends, and both together `Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework`, whose
outbox keeps the events with the application's own changes. With `Keryx` beside the first, it gets `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus` and `Rocket.Surgery.LaunchPad.Events.Consumers`, to
[receive events](../../concepts/events/#receiving-events), and beside both `Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework`, whose inbox has each received event handled once. `Rocket.Surgery.LaunchPad.Events.AzureFunctions`, which sends that outbox and cleans the inbox
[from an Azure Functions application](../../concepts/events/#sending-from-azure-functions), is never added: reference it yourself. The same goes for `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions`, with which such an
application [receives events](../../concepts/events/#receiving-in-azure-functions). A worker or a
library references `Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus` to send and `Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus` to receive, in place of `Azure.Messaging.ServiceBus`.

Each package that sends brings `Rocket.Surgery.LaunchPad.Events.Producers`, which has `IEventPublisher`. Reference that one alone in a library
that publishes events and leaves it to the application how they are sent. A library that only declares events needs Foundation.

A project that references a transport package also gets `Rocket.Surgery.LaunchPad.Events.AsyncApi`, which describes those events in
[AsyncAPI documents](../../concepts/events/#asyncapi-documents). [Integration packages](../../concepts/integration-packages/#events) has the
exact rules, and what they mean for a worker or a library.

[Access rules](../../concepts/authorization/) on requests are opt-in, and no library stands for them. A project that declares requests references the
package itself:

```xml
<PackageReference Include="Rocket.Surgery.LaunchPad.Authorization" Version="1.0.0" />
```

An ASP.NET Core application that references it also gets `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`, without which it has no caller.
`LaunchPadEnableAuthorization` turns that off. A HotChocolate server also needs `Rocket.Surgery.LaunchPad.Authorization.HotChocolate`, which it
references itself for now.

## Seeing what was added

The packages the SDK adds are ordinary `PackageReference` items marked `IsImplicitlyDefined`, so they show up in
`dotnet list package` and in the IDE's dependencies like any other. A package the project references itself is left as the
project wrote it, which is also how to pin one to another version.

## Turning a technology off

Set the technology's `LaunchPadEnable<Technology>` property to `false`. That removes its own package and every integration
package it is part of:

```xml
<PropertyGroup>
  <!-- keeps NodaTime, drops Rocket.Surgery.LaunchPad.NodaTime and Rocket.Surgery.LaunchPad.NodaTime.HotChocolate -->
  <LaunchPadEnableNodaTime>false</LaunchPadEnableNodaTime>
</PropertyGroup>
```

`LaunchPadEnableHosting`, `LaunchPadEnableAspNetCore` and `LaunchPadEnableOpenTelemetry` turn off the packages that come with the
host model; `LaunchPadEnableOtlpExporter` turns off the OTLP exporter alone. `LaunchPadEnableEventsAsyncApi` turns off the AsyncAPI documents of
events, `LaunchPadEnableEventsAzureServiceBus` what Azure Service Bus adds, `LaunchPadEnableEventsConsumers` what receives, and `LaunchPadEnableEventsEntityFramework` its outbox and inbox alone. Dovetail's own
packages have properties of their own, such as `DovetailEnableSerilog` and `DovetailEnableOpenTelemetry`.

## Logging and telemetry sinks

Serilog sinks and enrichers and OpenTelemetry instrumentations are chosen the same way: reference the package, and the
[template](../../concepts/templates/) that turns it on is written into the application.

```xml
<ItemGroup>
  <PackageReference Include="Serilog.Sinks.Console" Version="6.1.1" />
  <PackageReference Include="Serilog.Sinks.Async" Version="2.1.0" />
  <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" Version="1.20.1" />
</ItemGroup>
```

gives an ASP.NET Core application `LaunchPadSerilogConsoleJoint` and `LaunchPadAspNetCoreInstrumentationJoint`.
