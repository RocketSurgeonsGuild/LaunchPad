using System.Text.Json;
using System.Text.Json.Serialization;

using ConsoleAppFramework;

using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Refit;

using Showcase.MissionTool.LaunchSite;

using FactoryClient = Factory.Factory.FactoryClient;
using ProblemDetails = Showcase.MissionTool.LaunchSite.ProblemDetails;

namespace Showcase.MissionTool;

/// <summary>
///     Registers the commands. ConsoleAppFramework reads the <c>Add</c> calls in the application's own compilation, so this joint has to be
///     in the application.
/// </summary>
[DovetailExport]
internal sealed class CommandsJoint : IConsoleAppJoint
{
    public void Register(IDovetailContext context, ConsoleApp.ConsoleAppBuilder app) => app.Add<MissionCommands>();
}

/// <summary>
///     What the commands need. The SDK writes Program.cs, so the application's own services are a joint, as LaunchPad's are. Chirograph's
///     joint registers <see cref="ILaunchSiteClient" />; this one says how it signs in.
/// </summary>
[DovetailExport]
internal sealed class ToolServicesJoint : IServiceJoint
{
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ServiceAccount>();
        services.AddHttpClient(ServiceAccount.ClientName);
        // "https+http://launch-site" is a name: the AppHost puts its addresses in the configuration, and this reads them from there.
        services.AddServiceDiscovery();
        services.AddSingleton(LaunchSiteJson.Settings);
        // The factory, over gRPC, found by the name the AppHost gave it.
        services.AddTransient<ServiceAccountHandler>();
        services.AddGrpcClient<FactoryClient>(static options => options.Address = new("https://factory")).AddHttpMessageHandler<ServiceAccountHandler>();
        services.Configure<LaunchSiteClientOptions>(
            static options =>
            {
                options.Authentication = LaunchSiteClientAuthentication.Bearer;
                options.TokenProvider = static (provider, cancellationToken) => provider.GetRequiredService<ServiceAccount>().GetTokenAsync(cancellationToken);
            }
        );
    }
}

/// <summary>The JSON of <see cref="ILaunchSiteClient" />: Refit reads and writes the generated models through this context, never through reflection.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GetInventoryResponse))]
[JsonSerializable(typeof(OffsetPageOfLaunchModel))]
[JsonSerializable(typeof(PlanLaunchRequest))]
[JsonSerializable(typeof(PlanLaunchResponse))]
[JsonSerializable(typeof(ProblemDetails))]
internal sealed partial class LaunchSiteJson : JsonSerializerContext
{
    /// <summary>The settings the generated registration takes from the container.</summary>
    /// <remarks>Created when first read: <see cref="Default" /> is initialized in the generated part, after a field initializer of this one may run.</remarks>
    public static RefitSettings Settings => field ??= new(new SystemTextJsonContentSerializer(Default.Options));
}
