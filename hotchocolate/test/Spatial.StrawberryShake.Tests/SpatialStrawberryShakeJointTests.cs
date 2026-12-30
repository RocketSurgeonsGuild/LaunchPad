using System.Reflection;
using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake;
using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Joints;
using Rocket.Surgery.LaunchPad.Spatial.StrawberryShake.Rivets;
using ISerializer = StrawberryShake.Serialization.ISerializer;

namespace Spatial.StrawberryShake.Tests;

public class SpatialStrawberryShakeJointTests
{
    [Test]
    public async Task Registers_The_Spatial_Serializers_As_Singletons()
    {
        var services = new ServiceCollection();
        new SpatialStrawberryShakeJoint().Register(await JointContext.Create(), services);

        await services.Where(x => x.ServiceType == typeof(ISerializer)).Select(x => (x.ImplementationType, x.Lifetime)).Should().BeEquivalentTo(
            [
                (typeof(GeometrySerializer), ServiceLifetime.Singleton),
                (typeof(PositionSerializer), ServiceLifetime.Singleton),
                (typeof(CoordinatesSerializer), ServiceLifetime.Singleton),
            ],
            CollectionOrdering.Matching
        );
    }

    [Test]
    public async Task Is_Exported_As_A_Core_Joint_Without_Ordering_Or_Gating()
    {
        var export = Exports.Joints().Single(x => x.Joint is SpatialStrawberryShakeJoint);

        await export.HostType.Should().BeEqualTo(DovetailHostType.Undefined);
        await export.Dependencies.Should().BeEmpty();
        // The generated export metadata does not carry the category in Dovetail 0.3.0, so the attribute is what declares it.
        await typeof(SpatialStrawberryShakeJoint).GetCustomAttribute<DovetailCategoryAttribute>()!.Category.ToString().Should().BeEqualTo(DovetailCategory.Core);
    }
}
