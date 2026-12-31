# Rocket.Surgery.LaunchPad.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.AspNetCore`
- Version: `2.0.1-pr.1823`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3779-merge.Sha.8931aa64c1c6ac1771ee38cae8348abc786e8ac8/foundation/src/AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.AspNetCore)

## Namespaces

### Microsoft.Extensions.DependencyInjection

- [RocketSurgeryLaunchPadAspNetCoreValidatorsServiceCollectionExtensions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/rocketsurgerylaunchpadaspnetcorevalidatorsservicecollectionextensions.md) -- `class` `static` -- Registers the validators of Rocket.Surgery.LaunchPad.AspNetCore.

### Rocket.Surgery.LaunchPad.AspNetCore

- [ApiDocument](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/apidocument.md) -- `record` `sealed` -- A document for the viewer of `Rocket.Surgery.LaunchPad.Scalar` to list after the application's OpenAPI documents, which it finds itself: an AsyncAPI document, for one.
- [EventHostAuthorization](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/eventhostauthorization.md) -- `class` `static` -- Authorizes the endpoint of an event host. The code LaunchPad's analyzer writes for the host calls it.
- [LaunchPadHealthCheckExtensions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckextensions.md) -- `class` `static` -- Maps LaunchPad's health check endpoints.
- [LaunchPadRequestLogging](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestlogging.md) -- `class` `static` -- The level and the properties LaunchPad gives the request log event that Serilog's request logging writes.
- [LaunchPadRequestLoggingExtensions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingextensions.md) -- `class` `static` -- Adds Serilog's request logging with LaunchPad's defaults.
- [LaunchPadRequestLoggingOptions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions.md) -- `class` `sealed` -- What LaunchPad's request logging ( `UseLaunchPadRequestLogging`) adds to the event of each request.
- [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) -- `class` `sealed` -- The default `Foundation.IIdempotencyScope` of an ASP.NET Core application: the user of the current request, by the issuer and the value of the `ClaimTypes.NameIdentifier` claim or else the `sub` claim. A user who is signed in without one is `IdempotencyCaller.Unknown`, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope doesn't know, so there the caller is `IdempotencyCaller.Unknown` too.

### Rocket.Surgery.LaunchPad.AspNetCore.HealthChecks

- [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md) -- `class` `sealed` -- Where LaunchPad maps the health check endpoints ( `MapLaunchPadHealthChecks`), and on which port.
- [LaunchPadHealthCheckOptionsGeneratedValidator](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptionsgeneratedvalidator.md) -- `class` `sealed` -- Validates a [LaunchPadHealthCheckOptions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions.md): every rule declared for it, by the attributes of its members and by the functions and classes that validate it, and the rules of what it derives from.
- [LaunchPadHealthCheckResponseWriter](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckresponsewriter.md) -- `class` `static` -- Writes a `HealthChecks.HealthReport` as JSON in the shape the HealthChecks.UI dashboard reads ( `UIResponseWriter`).

### Rocket.Surgery.LaunchPad.AspNetCore.Joints

- [HealthChecksJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/healthchecksjoint.md) -- `class` `sealed` -- Registers the health check services and the options of LaunchPad's health check endpoints ( `MapLaunchPadHealthChecks`), bound from the [LaunchPadHealthCheckOptions.SectionName](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadhealthcheckoptions/fields.md#sectionname) configuration section. Implements the `Joints.IServiceJoint`
- [IdempotencyScopeJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/idempotencyscopejoint.md) -- `class` `sealed` -- Scopes idempotency keys to the authenticated user who sends them: registers [UserIdempotencyScope](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/useridempotencyscope.md) as the `Foundation.IIdempotencyScope`, unless the application registered its own. An application that registers its own after this joint replaces it too. Implements the `Joints.IServiceJoint`
- [OpenApiWithoutEndpointsJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/openapiwithoutendpointsjoint.md) -- `class` `sealed` -- Takes OpenAPI out of an application without routing, such as a worker service that references a library with HTTP hosts. What describes the operations needs the endpoints of a web application: without them a host that checks its services, as it does in development, isn't built, and the build of an application that writes its documents fails on the OpenAPI ones. Implements the `Joints.IServiceJoint`
- [ProblemDetailsJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/problemdetailsjoint.md) -- `class` `sealed` -- Registers problem details, and answers the LaunchPad exceptions the exception handler catches with their status and what they say. Rocket.Surgery.LaunchPad.AspNetCore.Mvc also fills in their title and type from MVC's client error mapping. Implements the `Joints.IServiceJoint`
- [SerilogRequestLoggingJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/serilogrequestloggingjoint.md) -- `class` `sealed` -- Wires Serilog's request logging into ASP.NET Core: the `IDiagnosticContext` that `UseLaunchPadRequestLogging` collects the request's properties in, and the [LaunchPadRequestLoggingOptions](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/launchpadrequestloggingoptions.md). Rocket.Surgery.LaunchPad.AspNetCore.Mvc adds the MVC and Razor Pages filters that add the action and the page handler. Implements the `Joints.IServiceJoint`
- [SystemJsonTextJoint](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.aspnetcore/systemjsontextjoint.md) -- `class` `sealed` -- Applies the existing System.Text.Json options to the HTTP JSON options, which Minimal APIs, problem details and OpenAPI use. Rocket.Surgery.LaunchPad.AspNetCore.Mvc applies them to MVC's JSON options too. Implements the `Joints.IServiceJoint`
