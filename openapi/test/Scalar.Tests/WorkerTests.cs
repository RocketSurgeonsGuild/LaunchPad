using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Scalar.Tests;

/// <summary>
///     A worker service gets OpenAPI through a library that declares HTTP hosts, whose joint registers their documents. In Development a host
///     checks that each of its services can be made, and what describes endpoints can't be without them. The test is here, as this project has
///     OpenAPI and not MVC, whose own joint is for web applications only.
/// </summary>
public class WorkerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Start_In_Development()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development", ApplicationName = "Worker" });
        // As the joint of the library's documents does.
        builder.Services.AddOpenApi("internal");
        using var host = await builder.ConfigureDovetail(Cancellation);

        await host.StartAsync(Cancellation);

        await host.Services.GetServices<IApiDescriptionGroupCollectionProvider>().Should().BeEmpty();
        await host.StopAsync(Cancellation);
    }
}
