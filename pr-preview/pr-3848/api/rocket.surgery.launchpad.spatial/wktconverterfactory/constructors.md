# WktConverterFactory Constructors

- Package: [Rocket.Surgery.LaunchPad.Spatial](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.spatial.md)
- Type: [WktConverterFactory](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.spatial/wktconverterfactory.md)
- Kind: `Constructors`
- Members: `4`

A converter for

<a id="constructor-geometryfactory-bool-string"></a>

## WktConverterFactory(GeometryFactory, bool, string)

- Name: `Constructor(GeometryFactory, bool, string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Spatial/WktConverterFactory.cs#L16-L30)

A converter for

```csharp
public sealed class WktConverterFactory
{
    public WktConverterFactory(
        GeometryFactory factory,
        bool writeGeometryBBox,
        string idPropertyName)
    {
        // ...
    }
}
```

## Parameters

- `factory` (`GeometryFactory`)
  Creates the geometries that are read.
- `writeGeometryBBox` (`bool`)
  Whether a "bbox" is written for a plain geometry.
- `idPropertyName` (`string`)
  The name of the `Features.IAttributesTable` property that stands for a feature's "id".

<a id="constructor"></a>

## WktConverterFactory

- Name: `Constructor`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Spatial/WktConverterFactory.cs#L36-L38)

Creates an instance of this class using the defaults.

```csharp
public sealed class WktConverterFactory
{
    public WktConverterFactory()
    {
        // ...
    }
}
```

<a id="constructor-geometryfactory"></a>

## WktConverterFactory(GeometryFactory)

- Name: `Constructor(GeometryFactory)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Spatial/WktConverterFactory.cs#L46-L48)

Creates an instance of this class using the provided `Geometries.GeometryFactory` and defaults for other values.

```csharp
public sealed class WktConverterFactory
{
    public WktConverterFactory(
        GeometryFactory factory)
    {
        // ...
    }
}
```

## Parameters

- `factory` (`GeometryFactory`)

<a id="constructor-geometryfactory-bool"></a>

## WktConverterFactory(GeometryFactory, bool)

- Name: `Constructor(GeometryFactory, bool)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Spatial/WktConverterFactory.cs#L58-L60)

Creates an instance of this class using the provided `Geometries.GeometryFactory`, the given value for whether or not we should write out a "bbox" for a plain geometry, and defaults for all other values.

```csharp
public sealed class WktConverterFactory
{
    public WktConverterFactory(
        GeometryFactory factory,
        bool writeGeometryBBox)
    {
        // ...
    }
}
```

## Parameters

- `factory` (`GeometryFactory`)
- `writeGeometryBBox` (`bool`)
