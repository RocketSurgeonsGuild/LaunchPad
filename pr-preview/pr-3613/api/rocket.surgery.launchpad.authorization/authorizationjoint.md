# AuthorizationJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1500`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/Authorization/Joints/AuthorizationJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers what [AuthorizationCheck](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/authorizationcheck.md) needs, ASP.NET Core's authorization services, and the self test that runs when the host starts. Without it every request fails. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

public class AuthorizationJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

It registers no [ICallerProvider](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/icallerprovider.md): without one there is no caller.

## Constructors

- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/authorizationjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.authorization/authorizationjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
