# GeometrySerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [GeometrySerializer](/LaunchPad/pr-preview/pr-3843/api/rocket.surgery.launchpad.spatial.strawberryshake/geometryserializer.md)
- Kind: `Constructors`
- Members: `1`

General purpose Geometry Serializer

<a id="constructor"></a>
<a id="constructor-ioptions-jsonserializeroptions"></a>

## GeometrySerializer(IOptions<JsonSerializerOptions>)

- Name: `Constructor(IOptions<JsonSerializerOptions>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3843-merge.Sha.db3ef8e48ea688576dec17a0c008597f8556232a/hotchocolate/src/Spatial.StrawberryShake/GeometrySerializer.cs#L12)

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
