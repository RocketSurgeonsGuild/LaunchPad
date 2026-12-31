# RequireAccessOfAttribute<TRequest>

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Authorization.AspNetCore/RequireAccessOfAttribute.cs)
- Inherits: `Attribute`
- Implements: `IAuthorizationRequirementData`, `IScopeChallengeMetadata`

Lets a caller use an endpoint only when they may send a request of this type: the access rules of the request are checked at the endpoint, before anything of the call is read. Put it on a controller's action, a method of a gRPC service or of a SignalR hub, or a Minimal API handler; [AccessEndpointConventionBuilderExtensions](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.authorization.aspnetcore/accessendpointconventionbuilderextensions.md) does the same for an endpoint that is mapped.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

public sealed class RequireAccessOfAttribute<TRequest>
    : System.Attribute,
      Microsoft.AspNetCore.Authorization.IAuthorizationRequirementData,
      Rocket.Surgery.LaunchPad.AspNetCore.OpenApi.IScopeChallengeMetadata
{
    // ...
}
```

## Type Parameters

- `TRequest` -- The request.

## Remarks

It guards the endpoint and not the request, which the mediator checks again when it is sent. A refusal is answered as the `Unauthorized` or `Forbidden` case of a union response is, with the scopes in `WWW-Authenticate`.

The rules are added to what else guards the endpoint. An application doesn't start when the endpoint, its controller or its group also allows anonymous callers, for which ASP.NET Core would turn the rules off.

A request with no access rule lets nobody in, unless it says `Authorization.AllowAnonymousRequestAttribute`.

## Constructors

- [RequireAccessOfAttribute](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1/constructors.md#constructor)

## Methods

- [GetRequirements](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1/methods.md#getrequirements) : `IEnumerable<IAuthorizationRequirement>` -- Returns `Authorization.IAuthorizationRequirement` that should be satisfied for authorization.
- [ToString](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.authorization.aspnetcore/requireaccessofattribute-1/methods.md#tostring) : `string` -- Returns a string that represents the current object.
