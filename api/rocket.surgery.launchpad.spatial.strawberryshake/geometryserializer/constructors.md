# GeometrySerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [GeometrySerializer](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/geometryserializer.md)
- Kind: `Constructors`
- Members: `1`

General purpose Geometry Serializer

<a id="constructor"></a>
<a id="constructor-ioptions-jsonserializeroptions"></a>

## GeometrySerializer(IOptions<JsonSerializerOptions>)

- Name: `Constructor(IOptions<JsonSerializerOptions>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.a68fecf71677f75e1bbf2769a8fdc7a45ba763d0/hotchocolate/src/Spatial.StrawberryShake/GeometrySerializer.cs#L12)

General purpose Geometry Serializer

```csharp
public sealed class GeometrySerializer
{
    public GeometrySerializer(
        IOptions<JsonSerializerOptions> options)
    {
        // ...
    }
}
```

## Parameters

- `options` (`IOptions<JsonSerializerOptions>`)
  The JSON options geometries are read and written with.
