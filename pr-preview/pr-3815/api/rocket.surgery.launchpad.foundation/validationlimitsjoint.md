# ValidationLimitsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1552`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3815-merge.Sha.37f5de8c412fbaf3908b4c9fcf44db148e260aa6/foundation/src/Foundation/Joints/ValidationLimitsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Checks the application's [ValidationLimits](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimits.md) when it starts. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

public sealed class ValidationLimitsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [ValidationLimitsJoint](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimitsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3815/api/rocket.surgery.launchpad.foundation/validationlimitsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
