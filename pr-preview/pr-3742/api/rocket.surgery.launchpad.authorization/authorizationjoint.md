# AuthorizationJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1696`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.e5783604320422aeda43c28a134365191ac04a5b/foundation/src/Authorization/Joints/AuthorizationJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, the `Foundation.IIdempotencyScope` that keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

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

It registers no [ICallerProvider](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/icallerprovider.md): without one there is no caller. An application's own `Foundation.IIdempotencyScope` is kept, and LaunchPad's default one for ASP.NET Core comes after this joint and finds one registered.

## Constructors

- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/authorizationjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.authorization/authorizationjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
