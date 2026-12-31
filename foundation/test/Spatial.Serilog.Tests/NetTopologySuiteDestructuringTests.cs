using NetTopologySuite.Features;
using NetTopologySuite.Geometries;

using Rocket.Surgery.LaunchPad.Spatial;

using Serilog.Context;
using Serilog.Events;

namespace Spatial.Serilog.Tests;

public class NetTopologySuiteDestructuringTests : LoggerTest<TestRecord>
{
    [Test]
    public async Task Should_Destructure_NetTopologySuite_AttributesTable()
    {
        var value = new FeatureFactory().CreateRandomAttributes(
            ("id", TypeCode.Int32),
            ("label", TypeCode.String),
            ("number1", TypeCode.Double),
            ("number2", TypeCode.Int64)
        );

        using var _ = CaptureLogs(out var logs);
        Logger.Information("This is just a test {@Data}", value);
        await Verify(logs.Select(z => z.RenderMessage()));
    }

    [Test]
    [Arguments(OgcGeometryType.Point, 5, false)]
    [Arguments(OgcGeometryType.Point, 5, true)]
    [Arguments(OgcGeometryType.LineString, 5, false)]
    [Arguments(OgcGeometryType.LineString, 5, true)]
    [Arguments(OgcGeometryType.Polygon, 5, false)]
    [Arguments(OgcGeometryType.Polygon, 5, true)]
    [Arguments(OgcGeometryType.MultiPoint, 5, false)]
    [Arguments(OgcGeometryType.MultiPoint, 5, true)]
    [Arguments(OgcGeometryType.MultiLineString, 5, false)]
    [Arguments(OgcGeometryType.MultiLineString, 5, true)]
    [Arguments(OgcGeometryType.MultiPolygon, 5, false)]
    //    [Arguments(OgcGeometryType.MultiPolygon, 5, true)]
    public async Task Should_Destructure_NetTopologySuite_FeatureCollection(OgcGeometryType type, int num, bool threeD)
    {
        var fc = new FeatureCollection();
        for (var i = 0; i < num; i++)
        {
            fc.Add(
                FeatureFactory.Create(
                    type,
                    threeD,
                    ("id", TypeCode.Int32),
                    ("label", TypeCode.String),
                    ("number1", TypeCode.Double),
                    ("number2", TypeCode.Int64)
                )
            );
        }

        using var _ = CaptureLogs(out var logs);
        Logger.Information("This is just a test {@Data}", fc);
        await Verify(logs.Select(z => z.RenderMessage())).UseParameters(type, num, threeD);
    }

    [Test]
    [Arguments(OgcGeometryType.Point, false)]
    [Arguments(OgcGeometryType.Point, true)]
    [Arguments(OgcGeometryType.LineString, false)]
    [Arguments(OgcGeometryType.LineString, true)]
    [Arguments(OgcGeometryType.Polygon, false)]
    [Arguments(OgcGeometryType.Polygon, true)]
    [Arguments(OgcGeometryType.MultiPoint, false)]
    [Arguments(OgcGeometryType.MultiPoint, true)]
    [Arguments(OgcGeometryType.MultiLineString, false)]
    [Arguments(OgcGeometryType.MultiLineString, true)]
    [Arguments(OgcGeometryType.MultiPolygon, false)]
    //    [Arguments(OgcGeometryType.MultiPolygon, true)]
    public async Task Should_Destructure_NetTopologySuite_Geometry(OgcGeometryType type, bool threeD)
    {
        var geometry = new FeatureFactory().CreateRandomGeometry(type, threeD);

        using var _ = CaptureLogs(out var logs);
        Logger.Information("This is just a test {@Data}", geometry);
        await Verify(logs.Select(z => z.RenderMessage())).UseParameters(type, threeD);
    }

    [Test]
    public async Task Should_Write_The_Bounding_Box_Of_A_Feature()
    {
        var feature = new Feature(new LineString([new(1, 2), new(3, 4)]), new AttributesTable()) { BoundingBox = new(1, 3, 2, 4) };

        await Rendered(feature).Should().Contain("bbox: [1, 2, 3, 4]");
        await Rendered(new FeatureCollection { feature }).Should().Contain("bbox: [1, 2, 3, 4]");
    }

    // It would say the same again.
    [Test]
    public async Task Should_Not_Write_The_Bounding_Box_Of_A_Point()
    {
        var feature = new Feature(new Point(1, 2), new AttributesTable()) { BoundingBox = new(1, 1, 2, 2) };

        await Rendered(feature).Should().Contain("POINT (1 2)").And.NotContain("bbox");
    }

    [Test]
    public async Task Should_Not_Write_A_Bounding_Box_That_Is_Not_There()
    {
        var line = new LineString([new(1, 2), new(3, 4)]);

        await Rendered(new Feature(line, new AttributesTable())).Should().NotContain("bbox");
        await Rendered(new Feature(line, new AttributesTable()) { BoundingBox = new() }).Should().NotContain("bbox");
    }

    private string Rendered(object value)
    {
        using var _ = CaptureLogs(out var logs);
        Logger.Information("{@Data}", value);
        return logs.Single().RenderMessage();
    }

    public NetTopologySuiteDestructuringTests() : base(
        new(
            LogEventLevel.Information,
            configureLogger: (_, configuration) => configuration.Destructure.NetTopologySuiteTypes()
        )
    ) => LogContext.PushProperty("SourceContext", nameof(NetTopologySuiteDestructuringTests));
}
