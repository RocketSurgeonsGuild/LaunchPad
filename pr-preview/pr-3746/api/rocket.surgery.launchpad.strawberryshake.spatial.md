# Rocket.Surgery.LaunchPad.StrawberryShake.Spatial

- Package: `Rocket.Surgery.LaunchPad.StrawberryShake.Spatial`
- Version: `2.0.1-pr.1675`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3746-merge.Sha.b975b031372f088d538cec22a66da674441b38e5/hotchocolate/src/StrawberryShake.Spatial)
- NuGet: [Rocket.Surgery.LaunchPad.StrawberryShake.Spatial](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.StrawberryShake.Spatial)

## Namespaces

### Rocket.Surgery.LaunchPad.StrawberryShake.Spatial

- [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.strawberryshake.spatial/coordinatesserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)
- [GeometrySerializer](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.strawberryshake.spatial/geometryserializer.md) -- `class` `sealed` -- General purpose Geometry Serializer
- [PositionSerializer](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.strawberryshake.spatial/positionserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Position` scalar, a GeoJSON position ( `[x, y]` or `[x, y, z]`), as a `Geometries.Coordinate`

### Rocket.Surgery.LaunchPad.StrawberryShake.Spatial.Joints

- [StrawberryShakeSpatialJoint](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.strawberryshake.spatial/strawberryshakespatialjoint.md) -- `class` `sealed` -- Adds the spatial serializers to StrawberryShake
