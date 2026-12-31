# SpatialStrawberryShakeJoint

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Version: `2.0.1-beta.721`
- Namespace: `Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Joints`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.b4e4a20ca9a0be03694e039be1f4adc79db64726/hotchocolate/src/Spatial.StrawberryShake/Joints/SpatialStrawberryShakeJoint.cs)
- Implements: `IDovetailJoint`, `IServiceJoint`

Adds the spatial serializers to StrawberryShake

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Joints;

public sealed class SpatialStrawberryShakeJoint
    : Joinery.Dovetail.Infrastructure.IDovetailJoint,
      Joinery.Dovetail.Joints.IServiceJoint
{
    // ...
}
```

## Constructors

- [SpatialStrawberryShakeJoint](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint/constructors.md#constructor)

## Methods

- [Register(IDovetailContext, IServiceCollection)](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint/methods.md#register-idovetailcontext-iservicecollection) -- Register the Service part.
