# SpatialStrawberryShakeJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [SpatialStrawberryShakeJoint](/LaunchPad/pr-preview/pr-3849/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint.md)
- Kind: `Methods`
- Members: `1`

Adds the spatial serializers to StrawberryShake

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3849-merge.Sha.67c817c77739a4d2a6396dca1800e475a4f32d2c/hotchocolate/src/Spatial.StrawberryShake/Joints/SpatialStrawberryShakeJoint.cs#L17-L21)

Register the Service part.

```csharp
public sealed class SpatialStrawberryShakeJoint
{
    public void Register(
        IDovetailContext context,
        IServiceCollection services)
    {
        // ...
    }
}
```

## Parameters

- `context` (`IDovetailContext`)
- `services` (`IServiceCollection`)
