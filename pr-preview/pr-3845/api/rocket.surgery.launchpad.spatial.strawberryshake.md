# Rocket.Surgery.LaunchPad.Spatial.StrawberryShake

- Package: `Rocket.Surgery.LaunchPad.Spatial.StrawberryShake`
- Version: `2.0.1-pr.1585`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/tree/Branch.pull-3845-merge.Sha.a8068d9df2918cfd5b408940caf8f903f36d8b71/hotchocolate/src/Spatial.StrawberryShake)
- NuGet: [Rocket.Surgery.LaunchPad.Spatial.StrawberryShake](https://www.nuget.org/packages/Rocket.Surgery.LaunchPad.Spatial.StrawberryShake)

## Namespaces

### Rocket.Surgery.LaunchPad.Spatial.StrawberryShake

- [CoordinatesSerializer](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.spatial.strawberryshake/coordinatesserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Coordinates` scalar, a list of positions of arbitrary depth (the coordinates of a `GeoJSONMultiPolygonType`, for example)
- [GeometrySerializer](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.spatial.strawberryshake/geometryserializer.md) -- `class` `sealed` -- General purpose Geometry Serializer
- [PositionSerializer](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.spatial.strawberryshake/positionserializer.md) -- `class` `sealed` -- Serializes HotChocolate's `Position` scalar, a GeoJSON position ( `[x, y]` or `[x, y, z]`), as a `Geometries.Coordinate`

### Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Joints

- [SpatialStrawberryShakeJoint](/LaunchPad/pr-preview/pr-3845/api/rocket.surgery.launchpad.spatial.strawberryshake/spatialstrawberryshakejoint.md) -- `class` `sealed` -- Adds the spatial serializers to StrawberryShake
