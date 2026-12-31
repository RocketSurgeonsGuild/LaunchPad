# GeometrySerializer

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Version: `2.0.1-beta.735`
- Namespace: `Rocket.Surgery.LaunchPad.Spatial.StrawberryShake`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.2b52b3069afe672e43bc9aa68ec1b18f52999bdf/hotchocolate/src/Spatial.StrawberryShake/GeometrySerializer.cs)
- Inherits: `JsonElementScalarSerializer<Geometry>`

General purpose Geometry Serializer

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;

public sealed class GeometrySerializer
    : Rocket.Surgery.LaunchPad.StrawberryShake.JsonElementScalarSerializer<NetTopologySuite.Geometries.Geometry>
{
    // ...
}
```

## Constructors

- [GeometrySerializer(IOptions<JsonSerializerOptions>)](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/geometryserializer/constructors.md#constructor-ioptions-jsonserializeroptions) -- General purpose Geometry Serializer
