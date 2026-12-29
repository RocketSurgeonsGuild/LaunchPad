# AccessEndpointConventionBuilderExtensions

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-beta.653`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.ca8c1a08b4af8b6658684fe859ba9c4a78ea6062/src/Authorization.AspNetCore/AccessEndpointConventionBuilderExtensions.cs)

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

- [RequireAccessOf(RouteHandlerBuilder)](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routehandlerbuilder) : `RouteHandlerBuilder` `extension` -- Lets a caller use the endpoint only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(RouteGroupBuilder)](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-routegroupbuilder) : `RouteGroupBuilder` `extension` -- Lets a caller use the endpoints of the group only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
- [RequireAccessOf(IEndpointConventionBuilder)](/LaunchPad/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions/methods.md#requireaccessof-iendpointconventionbuilder) : `IEndpointConventionBuilder` `extension` -- Lets a caller use what was mapped, all of a gRPC service or a SignalR hub for example, only when they may send a request of this type, as `AspNetCore.RequireAccessOfAttribute`1` does.
