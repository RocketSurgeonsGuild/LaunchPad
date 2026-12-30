# CoordinatesSerializer Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.spatial.strawberryshake.md)
- Type: [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3779/api/rocket.surgery.launchpad.spatial.strawberryshake/coordinatesserializer.md)
- Kind: `Constructors`
- Members: `1`

Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)

<a id="constructor"></a>

## CoordinatesSerializer

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3779-merge.Sha.a833fd60c517e0cf907a5d4fdc1d880df6dea90a/hotchocolate/src/Spatial.StrawberryShake/CoordinatesSerializer.cs#L15)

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
