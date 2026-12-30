using Joinery.Dovetail;
using Joinery.Dovetail.Joints;

using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Serilog.Events;

using TUnit.Core.Interfaces;

using IConfiguration = Microsoft.Extensions.Configuration.IConfiguration;

namespace Sample.BlazorWasm.Tests;

public abstract class HandleTestHostBase(LogEventLevel logLevel) : ContainerTest<TestRecord>(TestRecord.Create(logLevel)), IAsyncInitializer
{
    protected HandleTestHostBase() : this(LogEventLevel.Information) { }

    /// <summary>Registers in <paramref name="services" /> what the application's joints register, as the WebAssembly host does.</summary>
    public static async Task ApplyJoints(IServiceCollection services, CancellationToken cancellationToken)
    {
        // the imported joints: the generated Imports seed the Specular provider and, in a test project, the unit test host type
        var context = await DovetailContext.FromAsync(Imports.Joints(), cancellationToken);
        var configuration = new ConfigurationManager();
        await configuration.ApplyConfiguration(context, cancellationToken);
        context.Set<IConfiguration>(configuration);

        services.AddSingleton<IConfiguration>(configuration);
        await services.ApplyService(context, cancellationToken);
    }

    public async Task InitializeAsync()
    {
        ExcludeSourceContext(nameof(WebAssemblyHostBuilder));
        ExcludeSourceContext(nameof(WebAssemblyHost));

        var services = new ServiceCollection();
        await ApplyJoints(services, TestContext.CancellationToken);
        Populate(services);
    }
}
