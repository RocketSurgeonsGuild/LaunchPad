using Azure.Messaging.ServiceBus;

using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Context.Features;
using Microsoft.Azure.Functions.Worker.Invocation;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     Runs <see cref="SubscriptionFunction" />, which the executor the worker writes into the application doesn't know, as it wasn't there when
///     the application was built. That one would run nothing and report a success. The application's own functions are left to it.
/// </summary>
internal sealed class SubscriptionExecutor(IFunctionExecutor own) : IFunctionExecutor
{
    /// <summary>Puts this executor in front of the application's, which <c>FunctionsApplication.CreateBuilder</c> registers.</summary>
    /// <param name="services">The application's services. Without an executor among them it is no Azure Functions application, and stays as it is.</param>
    public static void Wrap(IServiceCollection services)
    {
        if (services.LastOrDefault(service => service.ServiceType == typeof(IFunctionExecutor) && !service.IsKeyedService) is not { } own) return;
        services.Remove(own);
        services.AddSingleton<IFunctionExecutor>(
            provider => new SubscriptionExecutor(
                (IFunctionExecutor)( own.ImplementationInstance
                                  ?? own.ImplementationFactory?.Invoke(provider)
                                  ?? ActivatorUtilities.CreateInstance(provider, own.ImplementationType!) )
            )
        );
    }

    public async ValueTask ExecuteAsync(FunctionContext context)
    {
        if (context.FunctionDefinition.EntryPoint != SubscriptionFunction.EntryPoint)
        {
            await own.ExecuteAsync(context).ConfigureAwait(false);
            return;
        }

        var binding = context.Features.Get<IFunctionInputBindingFeature>() ?? throw new InvalidOperationException("The worker binds no parameters.");
        var values = ( await binding.BindFunctionInputAsync(context).ConfigureAwait(false) ).Values;
        await SubscriptionFunction.RunAsync((ServiceBusReceivedMessage)values[0]!, (ServiceBusMessageActions)values[1]!, context).ConfigureAwait(false);
    }
}
