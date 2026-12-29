using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.AzureFunctions.AzureServiceBus;
using Rocket.Surgery.LaunchPad.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.AzureFunctions.Joints;

/// <summary>
///     Receives the events of the application's event hosts with Service Bus triggers, one function for each event, in place of the receiver of an
///     application that is always running: Azure Functions stops an application while no function runs, and starts it for a message.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     An application that receives nothing gets no functions. One that receives, but isn't built as an Azure Functions application, fails when it
///     starts.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public class ServiceBusTriggersJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<ServiceBusTriggerOptions>();
        services.AddSingleton<SubscriptionFunctions>();
        services.AddSingleton<IEventSubscriptionTriggers>(provider => provider.GetRequiredService<SubscriptionFunctions>());
        services.AddSingleton<IFunctionMetadataTransformer>(provider => provider.GetRequiredService<SubscriptionFunctions>());
        services.AddSingleton<IHostedService>(provider => provider.GetRequiredService<SubscriptionFunctions>());
        SubscriptionExecutor.Wrap(services);
    }
}
