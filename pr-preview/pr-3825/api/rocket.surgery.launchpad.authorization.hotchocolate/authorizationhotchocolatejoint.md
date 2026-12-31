# AuthorizationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/hotchocolate/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Gives the service scopes Hot Chocolate opens the caller of their GraphQL operation: those of query resolvers, of operations over a WebSocket and of a subscription's events. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints;

public sealed class AuthorizationHotChocolateJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

It registers no `Authorization.ICallerProvider`. Who the user of an HTTP request is comes from `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`. An application's own is asked in the scope of the operation, and its answer counts for all of them.

## Constructors

- [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.AuthorizationJoint`
