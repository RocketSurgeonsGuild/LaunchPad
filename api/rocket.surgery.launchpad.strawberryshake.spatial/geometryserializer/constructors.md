# GeometrySerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.StrawberryShake.Spatial](/LaunchPad/api/rocket.surgery.launchpad.strawberryshake.spatial.md)
- Type: [GeometrySerializer](/LaunchPad/api/rocket.surgery.launchpad.strawberryshake.spatial/geometryserializer.md)
- Kind: `Constructors`
- Members: `1`

General purpose Geometry Serializer

<a id="constructor"></a>
<a id="constructor-ioptions-jsonserializeroptions"></a>

## GeometrySerializer(IOptions<JsonSerializerOptions>)

- Name: `Constructor(IOptions<JsonSerializerOptions>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.874f8ab4c24c3dd1e209caa1d859b1fe1d0f4a15/src/StrawberryShake.Spatial/GeometrySerializer.cs#L11)

General purpose Geometry Serializer

```csharp
public class GeometrySerializer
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
