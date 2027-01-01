# CallerProviderJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Authorization](/LaunchPad/api/rocket.surgery.launchpad.authorization.md)
- Version: `2.0.1-beta.750`
- Namespace: `Rocket.Surgery.LaunchPad.Authorization.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.10cd3e0e076174cf1247b11c0ac1b1ffbe417653/foundation/src/Authorization/Joints/CallerProviderJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Registers an [ICallerProvider](/LaunchPad/api/rocket.surgery.launchpad.authorization/icallerprovider.md) that knows only whom a scope was given, such as a service identity, where neither the application nor LaunchPad's package for ASP.NET Core registered one. Implements the `Joints.IServiceJoint`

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

- [CallerProviderJoint](/LaunchPad/api/rocket.surgery.launchpad.authorization/callerproviderjoint/constructors.md#constructor)

## Properties

- [Priority](/LaunchPad/api/rocket.surgery.launchpad.authorization/callerproviderjoint/properties.md#priority) : `int` `get` -- Runs after every joint that doesn't say when it runs.

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.authorization/callerproviderjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
- [AuthorizationJoint](/LaunchPad/api/rocket.surgery.launchpad.authorization/authorizationjoint.md)
