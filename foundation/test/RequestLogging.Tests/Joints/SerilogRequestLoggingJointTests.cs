using Joinery.Dovetail.Joints;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Filters;
using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Joints;
using Serilog;
using Serilog.Extensions.Hosting;

namespace RequestLogging.Tests.Joints;

public class SerilogRequestLoggingJointTests
{
    [Test]
    public async Task Should_Add_The_Request_Logging_Filters_To_Mvc()
    {
        var services = await JointTestContext.ApplyServicesAsync<MvcSerilogRequestLoggingJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);

        var filters = provider
                     .GetRequiredService<IOptions<MvcOptions>>()
                     .Value
                     .Filters
                     .OfType<TypeFilterAttribute>()
                     .ToArray();

        await filters.Should().Contain(x => x.ImplementationType == typeof(SerilogLoggingActionFilter) && x.Order == 0);
        await filters.Should().Contain(x => x.ImplementationType == typeof(SerilogLoggingPageFilter) && x.Order == 0);
    }

    [Test]
    public async Task Should_Register_The_Diagnostic_Context_The_Filters_And_The_Middleware_Write_To()
    {
        var services = await JointTestContext.ApplyServicesAsync<SerilogRequestLoggingJoint>();
        using var provider = JointTestContext.BuildServiceProvider(services);

        await provider.GetRequiredService<IDiagnosticContext>().Should().BeSameReferenceAs(provider.GetRequiredService<DiagnosticContext>());
    }

    [Test]
    public async Task Should_Keep_A_Diagnostic_Context_That_Is_Already_Registered()
    {
        var existing = new DiagnosticContext(null);
        var services = new ServiceCollection().AddSingleton(existing);
        var context = await JointTestContext.CreateBuilder().AppendJoint<SerilogRequestLoggingJoint>().CreateAsync();
        await services.ApplyService(context);
        using var provider = JointTestContext.BuildServiceProvider(services);

        await provider.GetRequiredService<IDiagnosticContext>().Should().BeSameReferenceAs(existing);
    }
}
