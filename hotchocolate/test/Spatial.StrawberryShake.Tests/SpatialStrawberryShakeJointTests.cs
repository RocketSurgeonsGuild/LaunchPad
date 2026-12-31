using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;
using ISerializer = StrawberryShake.Serialization.ISerializer;

namespace Spatial.StrawberryShake.Tests;

public class SpatialStrawberryShakeJointTests
{
    [Test]
    public async Task Registers_The_Spatial_Serializers_As_Singletons()
    {
        var services = new ServiceCollection();
        // The joints as an application gets them.
        var context = await DovetailContext.FromAsync(Imports.Joints());
        await services.ApplyService(context);

        await services.Where(x => x.ServiceType == typeof(ISerializer)).Select(x => (x.ImplementationType, x.Lifetime)).Should().BeEquivalentTo(
            [
                (typeof(GeometrySerializer), ServiceLifetime.Singleton),
                (typeof(PositionSerializer), ServiceLifetime.Singleton),
                (typeof(CoordinatesSerializer), ServiceLifetime.Singleton),
            ],
            CollectionOrdering.Matching
        );
    }
}
