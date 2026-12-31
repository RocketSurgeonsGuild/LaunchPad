# AccessEndpointConventionBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3739-merge.Sha.2d9914cb04bc5347d2b404316af5b036d6bf3b44/foundation/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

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

- [RequireAccessOf(RouteHandlerBuilder)](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routehandlerbuilder) : `RouteHandlerBuilder` `extension` -- Lets a caller use the endpoint only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(RouteGroupBuilder)](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routegroupbuilder) : `RouteGroupBuilder` `extension` -- Lets a caller use the endpoints of the group only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(IEndpointConventionBuilder)](/LaunchPad/pr-preview/pr-3739/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-iendpointconventionbuilder) : `IEndpointConventionBuilder` `extension` -- Lets a caller use what was mapped, all of a gRPC service or a SignalR hub for example, only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
