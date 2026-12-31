# AuthorizationJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1888`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/foundation/src/Authorization/Joints/AuthorizationJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

public sealed class AuthorizationJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

It registers no [ICallerProvider](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/icallerprovider.md), which [CallerProviderJoint](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md) does where nothing else has. An application's own `Foundation.IIdempotencyScope` is kept, and LaunchPad's default one for ASP.NET Core comes after this joint and finds one registered.

## Constructors

- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/authorizationjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.authorization/authorizationjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
