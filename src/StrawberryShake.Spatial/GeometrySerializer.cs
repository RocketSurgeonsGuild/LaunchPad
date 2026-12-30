using System.Text.Json;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;

namespace Rocket.Surgery.LaunchPad.StrawberryShake.Spatial;

/// <summary>
/// General purpose Geometry Serializer
/// </summary>
/// <remarks>
/// Construct a new GeometrySerializer
/// </remarks>
/// <param name="options"></param>
public class GeometrySerializer(IOptions<JsonSerializerOptions> options) : JsonElementScalarSerializer<Geometry>("Geometry", options)
{
}
