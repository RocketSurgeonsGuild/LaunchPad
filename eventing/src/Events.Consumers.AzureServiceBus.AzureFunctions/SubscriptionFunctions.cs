using System.Text.Json.Nodes;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Azure.Functions.Worker.Invocation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     The functions that receive: one with a Service Bus trigger for each subscription of the application's event hosts, which the worker reports
///     to the host along with the application's own.
/// </summary>
internal sealed partial class SubscriptionFunctions(
    IEnumerable<EventSubscription> subscriptions,
    IOptions<AzureServiceBusOptions> options,
    IOptions<ServiceBusTriggerOptions> triggerOptions,
    IConfiguration configuration,
    IServiceProvider services,
    ILogger<SubscriptionFunctions> logger
) : IEventSubscriptionTriggers, IFunctionMetadataTransformer, IHostedLifecycleService
{
    private readonly Lazy<Dictionary<string, (EventSubscription Subscription, IEventReceiver Receiver)>> _functions = new(
        () => options.Value.Receive
            ? FunctionNames.For(subscriptions).ToDictionary(one => one.Name, one => (one.Subscription, one.Subscription.Receiver(services)), StringComparer.OrdinalIgnoreCase)
            : []
    );

    // Off unless the application sets it. The host doesn't need it on Kubernetes, where it always does so.
    private const string DrainSetting = "FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING";

    private readonly Lazy<TimeSpan?> _maxDuration = new(() => FunctionTimeout.MaxDuration(configuration, configuration["FUNCTIONS_APPLICATION_DIRECTORY"] ?? AppContext.BaseDirectory));

    public string Name => "LaunchPad events";

    /// <summary>How long one delivery may take in all, so that it ends before the host ends it.</summary>
    public TimeSpan? MaxDuration => _maxDuration.Value;

    /// <summary>How long a lock is renewed, for a handler that doesn't stop when it is told to: as long as the receiver of an application that is always running does.</summary>
    public TimeSpan MaxRenewal => options.Value.MaxHandlingTime + options.Value.MaxRetryDelay + TimeSpan.FromMinutes(1);

    /// <summary>What a function receives, and what handles it.</summary>
    public (EventSubscription Subscription, IEventReceiver Receiver) Find(string function) =>
        _functions.Value.TryGetValue(function, out var found) ? found : throw new InvalidOperationException($"The application receives nothing with the function {function}.");

    // What can't work at all stops the application here, before the worker tells the host anything.
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        if (_functions.Value.Count == 0) return Task.CompletedTask;

        // The host reports a function that nothing runs as a success, so this can't be left to the first event.
        if (services.GetService<IFunctionExecutor>() is not SubscriptionExecutor)
        {
            throw new InvalidOperationException(
                "The application receives events in Azure Functions, but nothing would run their handlers: the worker doesn't use LaunchPad's executor. "
              + "Build the application with FunctionsApplication.CreateBuilder(args) and ConfigureDovetail(), register no IFunctionExecutor after that, or turn receiving off with AzureServiceBusOptions.Receive."
            );
        }

        // Only what the application set itself: the defaults are for an application that is always running.
        var (settings, defaults) = (options.Value, new AzureServiceBusOptions());
        if (settings.MaxConcurrentEvents != defaults.MaxConcurrentEvents || settings.MaxWaitingEvents != defaults.MaxWaitingEvents || settings.CountWaitingEvents) LogConcurrency();
        if (settings.MaxHandlingTime != defaults.MaxHandlingTime && MaxDuration is { } limit && settings.MaxHandlingTime > limit) LogHandlingTime(settings.MaxHandlingTime, limit);
        if (!HasConnection(triggerOptions.Value.Connection)) LogConnection(triggerOptions.Value.Connection);
        if (!StopsReceivingFirst) LogDrain(DrainSetting);
        return Task.CompletedTask;
    }

    // A host that stops ends the worker first and its listeners after it. What it receives in between fails at once and is given back, many
    // times in a fraction of a second, until the broker takes the event for one that can't be handled.
    private bool StopsReceivingFirst =>
        ( bool.TryParse(configuration[DrainSetting], out var drains) && drains ) || configuration["KUBERNETES_SERVICE_HOST"] is { Length: > 0 };

    // Where the host looks for it. The host only logs that it found nothing, and the application's other functions run on.
    private bool HasConnection(string name) =>
        configuration.GetSection(name).Exists() || configuration.GetSection($"AzureWebJobs{name}").Exists() || configuration.GetConnectionString(name) is { } || configuration.GetConnectionString($"AzureWebJobs{name}") is { };

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Transform(IList<IFunctionMetadata> original)
    {
        ArgumentNullException.ThrowIfNull(original);

        foreach (var (name, (subscription, _)) in _functions.Value)
        {
            if (original.Any(function => string.Equals(function.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"The application has a function named {name}, which is the name of the one that receives {subscription.Topic} from the subscription {subscription.Name}. Rename the application's.");
            }

            LogReceives(subscription.Topic, subscription.Name, name);
            original.Add(
                new DefaultFunctionMetadata
                {
                    Name = name,
                    Language = "dotnet-isolated",
                    ScriptFile = SubscriptionFunction.ScriptFile,
                    EntryPoint = SubscriptionFunction.EntryPoint,
                    RawBindings = [Trigger(subscription)],
                }
            );
        }
    }

    // Never completed by the host: only the outcome of the handler does.
    private string Trigger(EventSubscription subscription) =>
        new JsonObject
        {
            ["name"] = SubscriptionFunction.MessageParameter,
            ["type"] = "serviceBusTrigger",
            ["direction"] = "In",
            ["properties"] = new JsonObject { ["supportsDeferredBinding"] = "True" },
            ["topicName"] = subscription.Topic,
            ["subscriptionName"] = subscription.Name,
            ["connection"] = triggerOptions.Value.Connection,
            ["autoCompleteMessages"] = false,
            ["cardinality"] = "One",
        }.ToJsonString();

    [LoggerMessage(LogLevel.Information, "{EventName} is received from the subscription {Subscription} by the function {Function}")]
    private partial void LogReceives(string eventName, string subscription, string function);

    [LoggerMessage(LogLevel.Warning, "The application receives events, but has no setting {Connection} that says from which namespace: set {Connection}__fullyQualifiedNamespace, or {Connection} to a connection string")]
    private partial void LogConnection(string connection);

    [LoggerMessage(LogLevel.Warning, "Set the application setting {Setting} to true. Without it Azure Functions goes on receiving for a moment when it stops the application, and an event that waits or is handled then can use up its deliveries and end in the dead-letter queue")]
    private partial void LogDrain(string setting);

    [LoggerMessage(LogLevel.Warning, "AzureServiceBusOptions.MaxConcurrentEvents, MaxWaitingEvents and CountWaitingEvents have no effect in Azure Functions: extensions.serviceBus.maxConcurrentCalls in host.json says how many events an instance handles at a time, those that wait for a retry included")]
    private partial void LogConcurrency();

    [LoggerMessage(LogLevel.Warning, "AzureServiceBusOptions.MaxHandlingTime is {MaxHandlingTime}, but a handler gets {Limit} at the most, as functionTimeout in host.json ends the function")]
    private partial void LogHandlingTime(TimeSpan maxHandlingTime, TimeSpan limit);
}
