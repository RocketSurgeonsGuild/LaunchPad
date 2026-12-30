# Rocket.Surgery.LaunchPad.StrawberryShake.Spatial

- Package: `Rocket.Surgery.LaunchPad.StrawberryShake.Spatial`
- Version: `2.0.1-pr.1585`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/hotchocolate/src/StrawberryShake.Spatial)
- NuGet: [Rocket.Surgery.LaunchPad.StrawberryShake.Spatial](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.StrawberryShake.Spatial)

## Namespaces

### Rocket.Surgery.LaunchPad.StrawberryShake.Spatial

- [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.strawberryshake.spatial/coordinatesserializer.md) -- `class` -- Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)
- [GeometrySerializer](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.strawberryshake.spatial/geometryserializer.md) -- `class` -- General purpose Geometry Serializer
- [PositionSerializer](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.strawberryshake.spatial/positionserializer.md) -- `class` -- Serializes HotChocolate's `Position` scalar, a GeoJSON position ( `[x, y]` or `[x, y, z]`), as a `Geometries.Coordinate`

### Rocket.Surgery.LaunchPad.StrawberryShake.Spatial.Joints

- [StrawberryShakeSpatialJoint](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.strawberryshake.spatial/strawberryshakespatialjoint.md) -- `class` -- Adds the spatial serializers to StrawberryShake
