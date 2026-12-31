# AuthorizationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1789`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3787-merge.Sha.2b6b905e19e8fce8467d4d6945cf395cfbeb2c35/hotchocolate/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs)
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

- [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3787/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.AuthorizationJoint`
