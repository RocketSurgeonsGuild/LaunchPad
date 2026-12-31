using System.Text.Json;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Rocket.Surgery.LaunchPad.StrawberryShake;

namespace Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;

/// <summary>
/// General purpose Geometry Serializer
/// </summary>
/// <param name="options">The JSON options geometries are read and written with.</param>
public sealed class GeometrySerializer(IOptions<JsonSerializerOptions> options) : JsonElementScalarSerializer<Geometry>("Geometry", options)
{
}
