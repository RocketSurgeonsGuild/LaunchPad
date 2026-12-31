# AuthorizationHotChocolateJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization.HotChocolate](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.authorization.hotchocolate.md)
- Version: `2.0.1-pr.1551`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3824-merge.Sha.cc3ffe286a54a8f5c29f170cbd2adbd730f9244c/hotchocolate/src/Authorization.HotChocolate/Joints/AuthorizationHotChocolateJoint.cs)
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

- [AuthorizationHotChocolateJoint](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3824/api/rocket.surgery.launchpad.authorization.hotchocolate/authorizationhotchocolatejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- `Joints.AuthorizationJoint`
