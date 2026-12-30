# AuthorizationAspNetCoreJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.AspNetCore](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization.aspnetcore.md)
- Version: `2.0.1-pr.1500`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.AspNetCore.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/Authorization.AspNetCore/Joints/AuthorizationAspNetCoreJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers who the caller is in an HTTP request, a Blazor Server session and a call to a SignalR hub, and what refuses a call at an endpoint with `AspNetCore.RequireAccessOfAttribute`1`. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore.Joints;

public class AuthorizationAspNetCoreJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

An application's own `Authorization.ICallerProvider` and `Authorization.IAuthorizationMiddlewareResultHandler` are kept.

## Constructors

- [AuthorizationAspNetCoreJoint](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization.aspnetcore/authorizationaspnetcorejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization.aspnetcore/authorizationaspnetcorejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.AuthorizationJoint`
