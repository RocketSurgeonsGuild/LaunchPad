# AuthorizationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1522`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3794-merge.Sha.62692baa2ca1ec8fe8c93736580a3c230de85c0a/hotchocolate/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs)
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

It registers no `Authorization.ICallerProvider`. Who the user of an HTTP request is comes from `Rocket.Surgery.LaunchPad.Authorization.AspNetCore`.

## Constructors

- [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3794/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.AuthorizationJoint`
