using System.Text.Json;

using Microsoft.Extensions.Options;

using NetTopologySuite;
using NetTopologySuite.Geometries;

using Rocket.Surgery.LaunchPad.Spatial;
using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;

namespace Spatial.StrawberryShake.Tests;

public class GeometrySerializerTests
{
    [Test]
    public async Task Should_Round_Trip_A_Geometry_As_GeoJson()
    {
        var serializer = new GeometrySerializer(SpatialOptions());
        var point = new Point(30, 10) { SRID = 4326, };

        var element = (JsonElement)serializer.Format(point)!;

        await element.GetProperty("type").GetString().Should().BeEqualTo("Point");
        await serializer.Parse(element).EqualsExact(point).Should().BeTrue();
        await serializer.TypeName.Should().BeEqualTo("Geometry");
    }

    // the options the spatial joint configures
    private static IOptions<JsonSerializerOptions> SpatialOptions() =>
        Options.Create(new JsonSerializerOptions(JsonSerializerDefaults.Web).ConfigureGeoJsonForLaunchPad(NtsGeometryServices.Instance.CreateGeometryFactory(4326)));
}
