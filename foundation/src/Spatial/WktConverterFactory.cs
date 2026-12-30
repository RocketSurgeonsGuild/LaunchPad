using System.Text.Json;
using System.Text.Json.Serialization;
using NetTopologySuite;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO.Converters;

namespace Rocket.Surgery.LaunchPad.Spatial;

/// <summary>
///     A converter for
/// </summary>
/// <param name="factory">Creates the geometries that are read.</param>
/// <param name="writeGeometryBBox">Whether a "bbox" is written for a plain geometry.</param>
/// <param name="idPropertyName">The name of the <see cref="IAttributesTable" /> property that stands for a feature's "id".</param>
public sealed class WktConverterFactory(GeometryFactory factory, bool writeGeometryBBox, string idPropertyName) : GeoJsonConverterFactory(factory, writeGeometryBBox, idPropertyName)
{
    private static readonly HashSet<Type> GeometryTypes =
    [
        typeof(Geometry),
        typeof(Point),
        typeof(LineString),
        typeof(Polygon),
        typeof(MultiPoint),
        typeof(MultiLineString),
        typeof(MultiPolygon),
        typeof(GeometryCollection),
    ];

    private readonly GeometryFactory _factory = factory;

    /// <summary>
    ///     Creates an instance of this class using the defaults.
    /// </summary>
    public WktConverterFactory()
        : this(NtsGeometryServices.Instance.CreateGeometryFactory(4326), false)
    {
    }

    /// <summary>
    ///     Creates an instance of this class using the provided <see cref="GeometryFactory" /> and
    ///     defaults for other values.
    /// </summary>
    /// <param name="factory"></param>
    public WktConverterFactory(GeometryFactory factory)
        : this(factory, false)
    {
    }

    /// <summary>
    ///     Creates an instance of this class using the provided <see cref="GeometryFactory" />, the
    ///     given value for whether or not we should write out a "bbox" for a plain geometry, and
    ///     defaults for all other values.
    /// </summary>
    /// <param name="factory"></param>
    /// <param name="writeGeometryBBox"></param>
    public WktConverterFactory(GeometryFactory factory, bool writeGeometryBBox)
        : this(factory, writeGeometryBBox, DefaultIdPropertyName)
    {
    }

    /// <inheritdoc />
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        return GeometryTypes.Contains(typeToConvert)
            ? new WktGeometryConverter(_factory)
            // ReSharper disable once NullableWarningSuppressionIsUsed
            : base.CreateConverter(typeToConvert, options)!;
    }
}



