# SpatialStrawberryShakeJoint Methods

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [SpatialStrawberryShakeJoint](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint.md)
- Kind: `Methods`
- Members: `1`

Adds the spatial serializers to StrawberryShake

<a id="register"></a>
<a id="register-idovetailcontext-iservicecollection"></a>

## Register(IDovetailContext, IServiceCollection)

- Name: `Register(IDovetailContext, IServiceCollection)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.6fbf513ab4b292db2a5131e579ed143d3e67b58e/hotchocolate/src/Spatial.StrawberryShake/Joints/SpatialStrawberryShakeJoint.cs#L17-L21)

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
