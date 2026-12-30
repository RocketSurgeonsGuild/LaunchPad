using System.Reflection;

using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;

using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.OpenApi.Joints;

namespace OpenApi.Tests.Joints;

public class OpenApiJointTests
{
    [Test]
    public async Task Should_Register_The_V1_Document()
    {
        var services = new ServiceCollection();
        new OpenApiJoint().Register(await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), [])), services);
        await using var provider = services.AddLogging().BuildServiceProvider();

        await provider.GetRequiredService<IOptionsMonitor<OpenApiOptions>>().Get("v1").DocumentName.Should().BeEqualTo("v1");
    }

    [Test]
    [Arguments(typeof(OpenApiJoint))]
    [Arguments(typeof(ValidationOpenApiJoint))]
    public async Task Should_Be_An_Application_Joint_That_Runs_In_Every_Host_Type(Type joint)
    {
        await ( await joint.GetCustomAttribute<DovetailCategoryAttribute>().Should().NotBeNull() )!.Category.ToString().Should().BeEqualTo(DovetailCategory.Application);
        await Attribute.GetCustomAttributes(joint).Should().All(z => z is not ( LiveJointAttribute or UnitTestJointAttribute or DovetailHostTypeAttribute ));
    }
}
