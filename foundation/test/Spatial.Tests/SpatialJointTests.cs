using System.Text.Json;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Spatial.Tests;

public class SpatialJointTests
{
    [Test]
    public async Task Registers_The_Geometry_Services()
    {
        var provider = await Register(new ServiceCollection());

        await provider.GetRequiredService<NtsGeometryServices>().Should().BeSameReferenceAs(NtsGeometryServices.Instance);
        await provider.GetRequiredService<GeometryFactory>().SRID.Should().BeEqualTo(4326);
    }

    [Test]
    public async Task Keeps_Geometry_Services_That_Are_Already_Registered()
    {
        var geometryServices = new NtsGeometryServices();
        var factory = geometryServices.CreateGeometryFactory(3857);

        var provider = await Register(new ServiceCollection().AddSingleton(geometryServices).AddSingleton(factory));

        await provider.GetRequiredService<NtsGeometryServices>().Should().BeSameReferenceAs(geometryServices);
        await provider.GetRequiredService<GeometryFactory>().Should().BeSameReferenceAs(factory);
    }

    [Test]
    public async Task Configures_The_System_Text_Json_Options_For_GeoJson()
    {
        var provider = await Register(new ServiceCollection());
        var options = provider.GetRequiredService<IOptions<JsonSerializerOptions>>().Value;

        await JsonSerializer.Deserialize<Point>("""{"type": "Point","coordinates": [30, 10]}""", options).Should().BeEqualTo(new Point(30, 10));
        await JsonSerializer.Serialize<Geometry>(new Point(30, 10), options).Should().BeEqualTo("""{"type":"Point","coordinates":[30,10]}""");
    }

    private static async Task<IServiceProvider> Register(IServiceCollection services)
    {
        // The joints as an application gets them.
        var context = await DovetailContext.FromAsync(Imports.Joints());
        await services.ApplyService(context);
        return services.BuildServiceProvider();
    }
}
