# Rocket.Surgery.LaunchPad.Spatial.StrawberryShake

- Package: `Rocket.Surgery.LaunchPad.Spatial.StrawberryShake`
- Version: `2.0.1-beta.747`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.main.Sha.8f6d9dd263a51acbd611c09d713c9e23dd4ea0f2/hotchocolate/src/Spatial.StrawberryShake)
- NuGet: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Spatial.StrawberryShake)

## Namespaces

### Rocket.Surgery.LaunchPad.Spatial.StrawberryShake

- [CoordinatesSerializer](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/coordinatesserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)
- [GeometrySerializer](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/geometryserializer.md) -- `class` `sealed` -- General purpose Geometry Serializer
- [PositionSerializer](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/positionserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Position` scalar, a GeoJSON position ( `[x, y]` or `[x, y, z]`), as a `Geometries.Coordinate`

### Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Joints

- [SpatialStrawberryShakeJoint](/LaunchPad/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint.md) -- `class` `sealed` -- Adds the spatial serializers to StrawberryShake
