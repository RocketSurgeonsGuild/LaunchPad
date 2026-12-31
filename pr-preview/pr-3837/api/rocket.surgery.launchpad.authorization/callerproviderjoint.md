# CallerProviderJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-pr.1576`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3837-merge.Sha.5a342e3c4802c064c5c717d0a5a555ec2b462d03/foundation/src/Authorization/Joints/CallerProviderJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers an [ICallerProvider](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

public sealed class CallerProviderJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Remarks

It runs after every joint that doesn't say when it runs, so that an application can add its own provider only where there is none, as a library does, and still have it used.

## Constructors

- [CallerProviderJoint](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/callerproviderjoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/callerproviderjoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/callerproviderjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [AuthorizationJoint](/LaunchPad/pr-preview/pr-3837/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
