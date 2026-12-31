using Joinery.Dovetail.Joints;

using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.NodaTime;
using Rocket.Surgery.LaunchPad.NodaTime.Rivets;

namespace NodaTime.Tests;

public class NodaTimeSerilogJointTests
{
    // The one an application gets from the package.
    private static ISerilogJoint Joint => NodaTimeExports.Joints().Select(static x => x.Joint).OfType<ISerilogJoint>().Single();

    [Test]
    public async Task Destructures_NodaTime_Values_As_The_Text_Of_Their_Iso_Patterns()
    {
        var context = await JointContext.Create();

        await SerilogRendering
           .RenderDestructured(configuration => Joint.Register(context, new ServiceCollection(), configuration), Instant.FromUtc(2022, 1, 1, 4, 4, 4))
           .Should().BeEqualTo("Value \"2022-01-01T04:04:04Z\"");
    }

    [Test]
    public async Task Destructures_The_NodaTime_Types_As_The_Serilog_Extension_Does()
    {
        var context = await JointContext.Create();
        var value = new Interval(Instant.FromUtc(2022, 1, 1, 4, 4, 4), Instant.FromUtc(2022, 1, 2, 4, 4, 4));

        var withJoint = SerilogRendering.RenderDestructured(configuration => Joint.Register(context, new ServiceCollection(), configuration), value);
        var withExtension = SerilogRendering.RenderDestructured(configuration => configuration.Destructure.NodaTimeTypes(), value);
        var withoutDestructuring = SerilogRendering.RenderDestructured(_ => { }, value);

        await withJoint.Should().BeEqualTo(withExtension);
        await withJoint.Should().NotBeEqualTo(withoutDestructuring);
    }
}
