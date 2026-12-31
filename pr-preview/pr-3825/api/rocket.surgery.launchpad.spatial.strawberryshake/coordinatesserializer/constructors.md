# CoordinatesSerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3825/api/rocket.surgery.launchpad.spatial.strawberryshake/coordinatesserializer.md)
- Kind: `Constructors`
- Members: `1`

Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)

<a id="constructor"></a>

## CoordinatesSerializer

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3825-merge.Sha.2eb4aa6ca855bf890d6ced35911f5ed6ac3b9f27/hotchocolate/src/Spatial.StrawberryShake/CoordinatesSerializer.cs#L15)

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
