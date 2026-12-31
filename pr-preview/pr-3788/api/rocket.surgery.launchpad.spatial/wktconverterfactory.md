# WktConverterFactory

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Spatial](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial.md)
- Version: `2.0.1-pr.1758`
- Namespace: `Rocket.Surgery.LaunchPad.Spatial`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3788-merge.Sha.bb95dfb7574d2b42e8677f48dcaaa255b821be25/foundation/src/Spatial/WktConverterFactory.cs)
- Inherits: `GeoJsonConverterFactory`

A converter for

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Spatial;

public sealed class WktConverterFactory
    : NetTopologySuite.IO.Converters.GeoJsonConverterFactory
{
    // ...
}
```

## Constructors

- [WktConverterFactory(GeometryFactory, bool, string)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial/wktconverterfactory/constructors.md#constructor-geometryfactory-bool-string) -- A converter for
- [WktConverterFactory](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial/wktconverterfactory/constructors.md#constructor) -- Creates an instance of this class using the defaults.
- [WktConverterFactory(GeometryFactory)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial/wktconverterfactory/constructors.md#constructor-geometryfactory) -- Creates an instance of this class using the provided `Geometries.GeometryFactory` and defaults for other values.
- [WktConverterFactory(GeometryFactory, bool)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial/wktconverterfactory/constructors.md#constructor-geometryfactory-bool) -- Creates an instance of this class using the provided `Geometries.GeometryFactory`, the given value for whether or not we should write out a "bbox" for a plain geometry, and defaults for all other values.

## Methods

- [CreateConverter(Type, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3788/api/rocket.surgery.launchpad.spatial/wktconverterfactory/methods.md#createconverter-type-jsonserializeroptions) : `JsonConverter` -- Creates a converter for a specified type.
