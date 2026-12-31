# AuthorizationJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1553`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3818-merge.Sha.e92107d22bc8fb6a88a2999e2f08307e3cbc9db0/foundation/src/Authorization/Joints/AuthorizationJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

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

It registers no [ICallerProvider](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization/icallerprovider.md), which [CallerProviderJoint](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization/callerproviderjoint.md) does where nothing else has. An application's own `Foundation.IIdempotencyScope` is kept, and LaunchPad's default one for ASP.NET Core comes after this joint and finds one registered.

## Constructors

- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization/authorizationjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3818/api/rocket.surgery.launchpad.authorization/authorizationjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
