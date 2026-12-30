# GeometrySerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.StrawberryShake.Spatial](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.strawberryshake.spatial.md)
- Type: [GeometrySerializer](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.strawberryshake.spatial/geometryserializer.md)
- Kind: `Constructors`
- Members: `1`

General purpose Geometry Serializer

<a id="constructor"></a>
<a id="constructor-ioptions-jsonserializeroptions"></a>

## GeometrySerializer(IOptions<JsonSerializerOptions>)

- Name: `Constructor(IOptions<JsonSerializerOptions>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/hotchocolate/src/StrawberryShake.Spatial/GeometrySerializer.cs#L11)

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
