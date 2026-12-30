using Microsoft.Extensions.DependencyInjection;
using StrawberryShake.Serialization;

namespace Rocket.Surgery.LaunchPad.StrawberryShake.Spatial.Joints;

/// <summary>
///     Adds the spatial serializers to StrawberryShake
/// </summary>
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class StrawberryShakeSpatialJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.AddSingleton<ISerializer, GeometrySerializer>();
        // the coordinates of the GeoJSON object types
        services.AddSingleton<ISerializer, PositionSerializer>();
        services.AddSingleton<ISerializer, CoordinatesSerializer>();
    }
}
