using System.Text.Json;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;

namespace Rocket.Surgery.LaunchPad.StrawberryShake.Spatial;

/// <summary>
/// General purpose Geometry Serializer
/// </summary>
/// <param name="options">The JSON options geometries are read and written with.</param>
public sealed class GeometrySerializer(IOptions<JsonSerializerOptions> options) : JsonElementScalarSerializer<Geometry>("Geometry", options)
{
}
