# CoordinatesSerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.spatial.strawberryshake/coordinatesserializer.md)
- Kind: `Constructors`
- Members: `1`

Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)

<a id="constructor"></a>

## CoordinatesSerializer

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/hotchocolate/src/Spatial.StrawberryShake/CoordinatesSerializer.cs#L15)

Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)

```csharp
public sealed class CoordinatesSerializer
{
    public CoordinatesSerializer()
    {
        // ...
    }
}
```

## Remarks

The depth depends on the geometry, so there is no one runtime type for it: the value is handed over as the JSON it was sent as.
