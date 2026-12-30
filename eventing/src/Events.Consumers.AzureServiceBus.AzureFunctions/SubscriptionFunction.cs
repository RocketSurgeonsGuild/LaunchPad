using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     The method every function of <see cref="SubscriptionFunctions" /> names as its entry point.
/// </summary>
/// <remarks>
///     The worker reads its parameters to bind them, and finds public methods only. It has no <c>[Function]</c>, so the worker's generators,
///     which would write a function for it into every application, leave it alone.
/// </remarks>
internal static class SubscriptionFunction
{
    /// <summary>The name of the parameter the trigger is bound to.</summary>
    public const string MessageParameter = "message";

    /// <summary>The method, as the worker finds it.</summary>
    public static string EntryPoint { get; } = $"{typeof(SubscriptionFunction).FullName}.{nameof(RunAsync)}";

    /// <summary>The assembly of the method, beside the application's.</summary>
    public static string ScriptFile { get; } = $"{typeof(SubscriptionFunction).Assembly.GetName().Name}.dll";

    /// <summary>
    ///     Handles one delivery. It succeeds when the message is settled, whatever the outcome was. Otherwise it fails, and the host gives the message
    ///     back if it still can.
    /// </summary>
    /// <param name="message">The message. The names in the attribute aren't read: the function's binding has them.</param>
    /// <param name="actions">Settles the message, through the host.</param>
    /// <param name="context">The run of the function.</param>
    public static async Task RunAsync([ServiceBusTrigger("topic", "subscription")] ServiceBusReceivedMessage message, ServiceBusMessageActions actions, FunctionContext context)
    {
        var services = context.InstanceServices;
        var functions = services.GetRequiredService<SubscriptionFunctions>();
        var (subscription, receiver) = functions.Find(context.FunctionDefinition.Name);
        // The host cancels the run when it stops, unless it waits for the functions that run.
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken, services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping);
        await using var delivery = new FunctionDelivery(
            message,
            actions,
            functions.MaxDuration,
            functions.MaxRenewal,
            services.GetRequiredService<TimeProvider>(),
            services.GetRequiredService<ILogger<FunctionDelivery>>(),
            stopping.Token
        );
        // The worker takes work before the application's own hosted services have started.
        if (!await delivery.WaitAsync(services.GetRequiredService<IHostApplicationLifetime>().ApplicationStarted).ConfigureAwait(false)) return;
        await services.GetRequiredService<EventDeliveryHandler>().HandleAsync(subscription, receiver, delivery).ConfigureAwait(false);
        delivery.ThrowIfNotSettled();
    }
}
