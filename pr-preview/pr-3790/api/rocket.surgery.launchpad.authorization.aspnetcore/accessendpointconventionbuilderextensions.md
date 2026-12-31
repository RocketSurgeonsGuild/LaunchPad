# AccessEndpointConventionBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1792`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3790-merge.Sha.c721c33efce040482b75e7ebe8b0b99a58bb717c/foundation/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

Puts the access rules of a request on an endpoint.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

public static class AccessEndpointConventionBuilderExtensions
{
    // ...
}
```

## Methods

- [RequireAccessOf(RouteHandlerBuilder)](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routehandlerbuilder) : `RouteHandlerBuilder` `extension` -- Lets a caller use the endpoint only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(RouteGroupBuilder)](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routegroupbuilder) : `RouteGroupBuilder` `extension` -- Lets a caller use the endpoints of the group only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(IEndpointConventionBuilder)](/LaunchPad/pr-preview/pr-3790/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-iendpointconventionbuilder) : `IEndpointConventionBuilder` `extension` -- Lets a caller use what was mapped, all of a gRPC service or a SignalR hub for example, only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
