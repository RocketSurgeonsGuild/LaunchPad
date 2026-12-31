using NetTopologySuite.Features;
using NetTopologySuite.Geometries;
using NetTopologySuite.IO;

using Rocket.Surgery.LaunchPad.Spatial;

namespace Spatial.Tests;

/// <summary>
///     What the log has of each spatial type. The shapes are written out, one of each type with and without heights, so that a coordinate that gets
///     lost on the way is a difference in the text.
/// </summary>
public class NetTopologySuiteDestructuringTests
{
    private const string Properties = """properties: { label: "Pad 39A", crew: 7, thrust: 34.5 }""";

    [Test]
    [MethodDataSource(nameof(Shapes))]
    public async Task Should_Log_A_Geometry_As_Its_Well_Known_Text(string shape) => await Logged(Read(shape)).Should().BeEqualTo($"Value \"{shape}\"");

    [Test]
    [MethodDataSource(nameof(Shapes))]
    public async Task Should_Log_The_Geometry_Of_Each_Feature_Of_A_Collection(string shape)
    {
        var features = new FeatureCollection { new Feature(Read("POINT (30 10)"), Attributes()), new Feature(Read(shape), Attributes()) };

        await Logged(features)
             .Should()
             .BeEqualTo(
                  $$"""Value { type: "FeatureCollection", features: [{ type: "Feature", geometry: "POINT (30 10)", {{Properties}} }, { type: "Feature", geometry: "{{shape}}", {{Properties}} }] }"""
              );
    }

    [Test]
    public async Task Should_Log_The_Attributes_By_Their_Names() =>
        await Logged(Attributes()).Should().BeEqualTo("""Value { label: "Pad 39A", crew: 7, thrust: 34.5 }""");

    public static IEnumerable<string> Shapes() =>
    [
        "POINT (30 10)",
        "POINT Z(30 10 5)",
        "LINESTRING (30 10, 10 30, 40 40)",
        "LINESTRING Z(30 10 5, 10 30 6, 40 40 7)",
        "POLYGON ((35 10, 45 45, 15 40, 10 20, 35 10), (20 30, 35 35, 30 20, 20 30))",
        "POLYGON Z((35 10 1, 45 45 2, 15 40 3, 10 20 4, 35 10 1), (20 30 5, 35 35 6, 30 20 7, 20 30 5))",
        "MULTIPOINT ((10 40), (40 30))",
        "MULTIPOINT Z((10 40 1), (40 30 2))",
        "MULTILINESTRING ((10 10, 20 20), (40 40, 30 30, 40 20))",
        "MULTILINESTRING Z((10 10 1, 20 20 2), (40 40 3, 30 30 4, 40 20 5))",
        "MULTIPOLYGON (((30 20, 45 40, 10 40, 30 20)), ((15 5, 40 10, 10 20, 15 5)))",
        "MULTIPOLYGON Z(((30 20 1, 45 40 2, 10 40 3, 30 20 1)), ((15 5 4, 40 10 5, 10 20 6, 15 5 4)))",
        "GEOMETRYCOLLECTION (POINT (40 10), LINESTRING (10 10, 20 20))",
        "GEOMETRYCOLLECTION Z(POINT Z(40 10 1), LINESTRING Z(10 10 2, 20 20 3))",
    ];

    private static Geometry Read(string shape) => new WKTReader().Read(shape);

    private static AttributesTable Attributes() => new() { { "label", "Pad 39A" }, { "crew", 7 }, { "thrust", 34.5 } };

    private static string Logged(object value) => SerilogRendering.RenderDestructured(static configuration => configuration.Destructure.NetTopologySuiteTypes(), value);
}
