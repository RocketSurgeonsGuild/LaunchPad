# GeometrySerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.StrawberryShake.Spatial](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.strawberryshake.spatial.md)
- Type: [GeometrySerializer](/LaunchPad/pr-preview/pr-3729/api/rocket.surgery.launchpad.strawberryshake.spatial/geometryserializer.md)
- Kind: `Constructors`
- Members: `1`

General purpose Geometry Serializer

<a id="constructor"></a>
<a id="constructor-ioptions-jsonserializeroptions"></a>

## GeometrySerializer(IOptions<JsonSerializerOptions>)

- Name: `Constructor(IOptions<JsonSerializerOptions>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3729-merge.Sha.6a1b86735d6a5aa9a50f969d018ff14d479c46b4/hotchocolate/src/StrawberryShake.Spatial/GeometrySerializer.cs#L11)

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
