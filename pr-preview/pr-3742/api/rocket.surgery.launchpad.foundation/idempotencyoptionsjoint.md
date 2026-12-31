# IdempotencyOptionsJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1686`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3742-merge.Sha.9628c6da2ac4002948f101fed0b3d70a31419f37/foundation/src/Foundation/Joints/IdempotencyOptionsJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Checks the application's [IdempotencyOptions](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/idempotencyoptions.md) when it starts. Implements the `Joints.IServiceJoint`

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

public sealed class IdempotencyOptionsJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [IdempotencyOptionsJoint](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/idempotencyoptionsjoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation/idempotencyoptionsjoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.

## See Also

- `Joints.IServiceJoint`
