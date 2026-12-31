using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Bielu.AspNetCore.AsyncApi.Services;
using ByteBard.AsyncAPI;
using ByteBard.AsyncAPI.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Core.FunctionMetadata;
using Microsoft.Azure.Functions.Worker.Invocation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

namespace Events.Consumers.AzureServiceBus.AzureFunctions.Tests;

/// <summary>
///     What the worker tells the host about the functions LaunchPad adds, and what keeps an application from starting.
/// </summary>
public class SubscriptionFunctionsTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Add_A_Function_For_Each_Subscription()
    {
        using var host = await Build(services => services.Configure<ServiceBusTriggerOptions>(options => options.Connection = "Payments"));

        var functions = Transform(host, new DefaultFunctionMetadata { Name = "Own" });

        await functions.Select(function => function.Name).Should().BeEquivalentTo(["Own", "payment_settled_billing", "payment_refused_billing", "launch_paid_launch_control"]);
        var added = functions[1];
        await added.EntryPoint.Should().BeEqualTo("Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions.SubscriptionFunction.RunAsync");
        await added.ScriptFile.Should().BeEqualTo("Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions.dll");
        var trigger = JsonNode.Parse(added.RawBindings!.Single())!;
        await ( (string?)trigger["type"] ).Should().BeEqualTo("serviceBusTrigger");
        await ( (string?)trigger["topicName"] ).Should().BeEqualTo("payment.settled");
        await ( (string?)trigger["subscriptionName"] ).Should().BeEqualTo("billing");
        await ( (string?)trigger["connection"] ).Should().BeEqualTo("Payments");
        await ( (bool)trigger["autoCompleteMessages"]! ).Should().BeFalse();
    }

    [Test]
    public async Task Should_Add_None_When_The_Application_Does_Not_Receive()
    {
        using var host = await Build(services => services.Configure<AzureServiceBusOptions>(options => options.Receive = false));

        await host.StartAsync(Cancellation);

        await Transform(host).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Refuse_A_Name_The_Application_Uses()
    {
        using var host = await Build();

        await Assert.That(() => Transform(host, new DefaultFunctionMetadata { Name = "Payment_Settled_Billing" })).Throws<InvalidOperationException>();
    }

    // Without an executor this is not a Functions application, and one that replaces LaunchPad's runs none of its functions: the host would
    // report each of them as a success.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Start_When_Nothing_Would_Run_The_Functions(bool replaced)
    {
        using var host = await Build(replaced ? services => AsFunctions(services) : null, replaced ? services => services.AddSingleton<IFunctionExecutor, Executor>() : null);

        var error = await Assert.That(() => host.StartAsync(Cancellation)).Throws<InvalidOperationException>();

        await error!.Message.Should().Contain("the worker doesn't use LaunchPad's executor");
    }

    // Without a namespace the receiver can't be made: that it isn't is what this shows.
    [Test]
    public async Task Should_Not_Receive_Beside_The_Triggers()
    {
        using var host = await Build(services => AsFunctions(services));

        await host.StartAsync(Cancellation);
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Say_Which_Options_Have_No_Effect()
    {
        var logs = new Logs();
        using var host = await Build(
            services => AsFunctions(services)
                       .AddSingleton<ILoggerProvider>(logs)
                       .Configure<AzureServiceBusOptions>(options => (options.MaxConcurrentEvents, options.MaxHandlingTime) = (2, TimeSpan.FromHours(1)))
        );

        await host.StartAsync(Cancellation);

        await logs.Warnings.Count(warning => warning.Contains("MaxConcurrentEvents", StringComparison.Ordinal)).Should().BeEqualTo(1);
        await logs.Warnings.Count(warning => warning.Contains("MaxHandlingTime is 01:00:00", StringComparison.Ordinal)).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(50, false)]
    [Arguments(100, true)]
    public async Task Should_Say_That_The_Places_Of_Events_That_Wait_Have_No_Effect(int maxWaitingEvents, bool countWaitingEvents)
    {
        var logs = new Logs();
        using var host = await Build(
            services => AsFunctions(services)
                       .AddSingleton<ILoggerProvider>(logs)
                       .Configure<AzureServiceBusOptions>(options => (options.MaxWaitingEvents, options.CountWaitingEvents) = (maxWaitingEvents, countWaitingEvents))
        );

        await host.StartAsync(Cancellation);

        await logs.Warnings.Count(warning => warning.Contains("MaxWaitingEvents", StringComparison.Ordinal)).Should().BeEqualTo(1);
    }

    // The host only logs an error about it, and the application's other functions run on.
    [Test]
    public async Task Should_Say_That_The_Connection_Is_Missing()
    {
        var logs = new Logs();
        using var host = await Build(services => AsFunctions(services).AddSingleton<ILoggerProvider>(logs).Configure<ServiceBusTriggerOptions>(options => options.Connection = "Elsewhere"));

        await host.StartAsync(Cancellation);

        await logs.Warnings.Single().Should().Contain("Elsewhere__fullyQualifiedNamespace");
    }

    // A host that stops would use up the deliveries of an event. On Kubernetes it needs no setting.
    [Test]
    [Arguments(Drain, null, 1)]
    [Arguments(Drain, "false", 1)]
    [Arguments(Drain, "True", 0)]
    [Arguments("KUBERNETES_SERVICE_HOST", "10.0.0.1", 0)]
    public async Task Should_Say_That_The_Host_Goes_On_Receiving_When_It_Stops(string setting, string? value, int warnings)
    {
        var logs = new Logs();
        using var host = await Build(services => AsFunctions(services).AddSingleton<ILoggerProvider>(logs), setting: setting, value: value);

        await host.StartAsync(Cancellation);

        await logs.Warnings.Count(warning => warning.Contains(Drain, StringComparison.Ordinal)).Should().BeEqualTo(warnings);
    }

    // The application's own functions are left to the executor the worker wrote for them.
    [Test]
    public async Task Should_Leave_Other_Functions_To_The_Application()
    {
        using var host = await Build(services => AsFunctions(services));
        var context = FunctionContext.Mock();
        var definition = FunctionDefinition.Mock();
        definition.EntryPoint.Returns("Throwaway.Own.Run");
        context.FunctionDefinition.Returns(definition.Object);

        await host.Services.GetRequiredService<IFunctionExecutor>().ExecuteAsync(context.Object);

        await host.Services.GetRequiredService<Ran>().Count.Should().BeEqualTo(1);
    }

    // The document is about the event host, however its events are received.
    [Test]
    public async Task Should_Describe_What_It_Receives_As_Any_Application()
    {
        using var host = await Build(services => AsFunctions(services));

        var document = JsonNode.Parse(( await host.Services.GetRequiredKeyedService<IAsyncApiDocumentProvider>("internal").GetAsyncApiDocumentAsync(Cancellation) ).SerializeAsJson(AsyncApiVersion.AsyncApi3_0))!;

        var operation = document["operations"]!["LaunchPayments.receive.launch.paid"]!;
        await ( (string?)operation["action"] ).Should().BeEqualTo("receive");
        await ( (string?)operation["bindings"]!["x-servicebus"]!["subscription"] ).Should().BeEqualTo("launch-control");
    }

    [Test]
    public async Task Should_Warn_About_Nothing_By_Default()
    {
        var logs = new Logs();
        using var host = await Build(services => AsFunctions(services).AddSingleton<ILoggerProvider>(logs));

        await host.StartAsync(Cancellation);

        await logs.Warnings.Should().BeEmpty();
    }

    private const string Drain = "FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING";

    private static List<IFunctionMetadata> Transform(IHost host, params IFunctionMetadata[] own)
    {
        List<IFunctionMetadata> functions = [.. own];
        host.Services.GetRequiredService<IFunctionMetadataTransformer>().Transform(functions);
        return functions;
    }

    // What FunctionsApplication.CreateBuilder registers, as far as it matters here.
    private static IServiceCollection AsFunctions(IServiceCollection services) => services.AddSingleton<Ran>().AddSingleton<IFunctionExecutor, Executor>();

    private static async Task<IHost> Build(Action<IServiceCollection>? configure = null, Action<IServiceCollection>? last = null, string setting = Drain, string? value = "true")
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection([new("ServiceBus:fullyQualifiedNamespace", "launch.servicebus.windows.net"), new(setting, value)]);
        if (last is { }) builder.ConfigureContainer(new DefaultServiceProviderFactory(), last);
        builder.Services.AddAzureServiceBusSubscription("payment.settled", "billing", "Tests.PaymentEvents", _ => new Receiver());
        builder.Services.AddAzureServiceBusSubscription("payment.refused", "billing", "Tests.PaymentEvents", _ => new Receiver());
        configure?.Invoke(builder.Services);
        return await builder.ConfigureDovetail(Cancellation);
    }

    private sealed class Ran
    {
        public int Count { get; set; }
    }

    private sealed class Executor(Ran ran) : IFunctionExecutor
    {
        public ValueTask ExecuteAsync(FunctionContext context)
        {
            ran.Count++;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Receiver : IEventReceiver
    {
        public ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken) => ValueTask.FromResult<Outcome>(new Done());
    }

    private sealed class Logs : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Warnings { get; } = [];

        public ILogger CreateLogger(string categoryName) => categoryName.StartsWith("Rocket.Surgery", StringComparison.Ordinal) ? this : Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning) Warnings.Enqueue(formatter(state, exception));
        }

        public void Dispose() { }
    }
}
