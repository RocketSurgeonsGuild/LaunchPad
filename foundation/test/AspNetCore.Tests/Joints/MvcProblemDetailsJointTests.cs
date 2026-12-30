using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Joints;

namespace AspNetCore.Tests.Joints;

public class MvcProblemDetailsJointTests
{
    // What an application's controllers answer with it is in AspNetCore.Mvc.Tests.
    [Test]
    public async Task Should_Leave_The_400_Of_An_Api_Controller_On()
    {
        var services = await JointTestContext.ApplyServicesAsync<MvcProblemDetailsJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);

        await provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value.SuppressModelStateInvalidFilter.Should().BeFalse();
    }
}
