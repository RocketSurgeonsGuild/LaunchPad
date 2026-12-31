# Rocket.Surgery.LaunchPad.Authorization.AspNetCore

- Package: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Version: `2.0.1-pr.1575`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3834-merge.Sha.7d739c2bf9387d3b0973ce580c7233e624027be8/foundation/src/Authorization.AspNetCore)
- NuGet: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Authorization.AspNetCore)

## Namespaces

### Rocket.Surgery.LaunchPad.Authorization.AspNetCore

- [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md) -- `class` `static` -- Puts the access rules of a request on an endpoint.
- [EventHostAccess](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.authorization.aspnetcore/eventhostaccess.md) -- `class` `static` -- Guards the endpoint of an event host with the access rules on its class. The code LaunchPad's analyzer writes for the host calls it.
- [RequireAccessOfAttribute<TRequest>](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1.md) -- `class` `sealed` -- Lets a caller use an endpoint only when they may send a request of this type: the access rules of the request are checked at the endpoint, before anything of the call is read. Put it on a controller's action, a method of a gRPC service or of a SignalR hub, or a Minimal API handler; [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md) does the same for an endpoint that is mapped.

### Rocket.Surgery.LaunchPad.Authorization.AspNetCore.Joints

- [AuthorizationAspNetCoreJoint](/LaunchPad/pr-preview/pr-3834/api/rocket.surgery.launchpad.authorization.aspnetcore/authorizationaspnetcorejoint.md) -- `class` `sealed` -- Registers who the caller is in an HTTP request, a Blazor Server session and a call to a SignalR hub, and what refuses a call at an endpoint with `AspNetCore.RequireAccessOfAttribute`1`. Implements the `Joints.IServiceJoint`
