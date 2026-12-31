using System.Collections.Concurrent;

using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;

using Events.AzureServiceBus.Tests;
using Events.AzureServiceBus.Tests.Broker;

using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     Azure Functions applications built from the packed packages receive the events of their event hosts in the real Functions host
///     (<c>func</c>), from a small AMQP broker that says what became of each message (<see cref="FakeServiceBus" />). They have no database and so
///     no inbox, which <see cref="SdkFunctionsInboxTests" /> has.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
[NeedsFunctionsHost]
public class SdkFunctionsTests(string targetFramework)
{
    private const string Worker = "Microsoft.Azure.Functions.Worker";
    private const string Triggers = "Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions";
    private const string Trace = "0af7651916cd43dd8448eb211c80319c";
    private const string Parent = "b7ad6b7169203331";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     With an event host in the application and one in a library, each with its handler, beside a function of the application's own.
    /// </summary>
    [Test]
    [Category("RealTime")]
    public async Task Should_Receive_The_Events_Of_Every_Event_Host()
    {
        var tree = await Application(targetFramework);
        using var broker = new FakeServiceBus();
        var written = Path.Combine(tree.Directory, $"{Guid.NewGuid():n}.txt");
        var administration = new ServiceBusAdministrationClient(broker.AdministrationConnectionString);
        await administration.CreateTopicAsync("by.hand", Cancellation);
        await administration.CreateSubscriptionAsync("by.hand", "hand", Cancellation);
        await using var host = Start(tree, broker, written);
        await host.Until(() => broker.Created.Count == 6, Cancellation);
        await using var client = new ServiceBusClient(broker.ConnectionString);

        await Send(client, "payment.settled", "done", "retry", "throw", "reject", "invalid", "unreadable");
        await Send(client, "payment.settled", Message("payment.settled", "unknown", """{"what":"done"}""", name: "payment.lost"));
        await Send(client, "payment.refused", "done");
        await Send(client, "by.hand", "done");
        await host.Until(() => broker.AllSettled.Count >= 11, Cancellation);
        // What comes next is the next event, so nothing was received a second time, by the triggers or by the receiver of an application that is
        // always running.
        await Send(client, "payment.settled", "next");
        await host.Until(() => broker.AllSettled.Any(settled => settled.MessageId == "next"), Cancellation);

        await broker.AllSettled.Select(settled => $"{settled.Subscription} {settled.MessageId} {settled.DeliveryCount} {settled.Outcome} {settled.Reason} {settled.Description?.Split(':')[0]}".Trim())
                    .Should()
                    .BeEquivalentTo(
                         [
                             "payment.settled/Subscriptions/billing done 1 completed",
                             "payment.settled/Subscriptions/billing retry 1 abandoned later",
                             "payment.settled/Subscriptions/billing retry 2 completed",
                             "payment.settled/Subscriptions/billing throw 1 abandoned System.InvalidOperationException",
                             "payment.settled/Subscriptions/billing throw 2 completed",
                             "payment.settled/Subscriptions/billing reject 1 dead-lettered No such payment It was never made.",
                             "payment.settled/Subscriptions/billing invalid 1 dead-lettered Invalid What",
                             "payment.settled/Subscriptions/billing unreadable 1 dead-lettered Unreadable The body of the message is null.",
                             "payment.settled/Subscriptions/billing unknown 1 dead-lettered UnknownEvent The message carries payment.lost, and not payment.settled.",
                             "payment.refused/Subscriptions/ledger done 1 completed",
                             "by.hand/Subscriptions/hand done 1 completed",
                             "payment.settled/Subscriptions/billing next 1 completed",
                         ]
                     );
        var lines = Read(written);
        await lines.Should().Contain("""own {"what":"done"}""");
        await lines.Where(line => line.StartsWith("handled", StringComparison.Ordinal))
                   .Should()
                   .BeEquivalentTo(["handled PaymentSettled done", "handled PaymentSettled retry", "handled PaymentSettled retry", "handled PaymentSettled throw", "handled PaymentSettled throw", "handled PaymentSettled reject", "handled PaymentRefused done", "handled PaymentSettled next"]);
        await lines.Where(line => line.StartsWith("span", StringComparison.Ordinal))
                   .Should()
                   .Contain($"span process payment.settled {Trace} {Parent} 2 done");
    }

    /// <summary>
    ///     The host is stopped while a handler runs: the handler's token is canceled, the event isn't completed and keeps most of its deliveries,
    ///     and the application that starts next gets it, once all of it has started.
    /// </summary>
    [Test]
    public async Task Should_Not_Lose_What_It_Handles_When_The_Host_Stops()
    {
        var tree = await Application(targetFramework);
        using var broker = new FakeServiceBus();
        var written = Path.Combine(tree.Directory, $"{Guid.NewGuid():n}.txt");
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await using (var host = Start(tree, broker, written, ("HANG", "true")))
        {
            await host.Until(() => broker.Created.Count == 4, Cancellation);
            await Send(client, "payment.settled", "hang");
            await host.Until(() => Read(written).Contains("handled PaymentSettled hang"), Cancellation);

            await host.Interrupt(Cancellation);
        }

        await broker.AllSettled.Count(settled => settled.Outcome is "completed").Should().BeEqualTo(0);
        await Read(written).Should().Contain("stopped PaymentSettled hang");
        // A subscription allows ten by default, and then the event is a dead letter. Without the host's setting (Start) one stop takes 14 to 82.
        await broker.AllSettled.Count.Should().BeLessThan(5);

        await using var next = Start(tree, broker, written, ("SLOW_START", "true"));
        await next.Until(() => broker.AllSettled.Any(settled => settled is { MessageId: "hang", Outcome: "completed" }), Cancellation);
        await string.Join(", ", Read(written).Where(line => !line.StartsWith("span", StringComparison.Ordinal)))
                    .Should()
                    .EndWith("handled PaymentSettled hang, stopped PaymentSettled hang, started, handled PaymentSettled hang");
    }

    /// <summary>
    ///     An application without a function or an event host of its own: both are in the library it references.
    /// </summary>
    [Test]
    public async Task Should_Receive_In_An_Application_Without_Functions_Of_Its_Own()
    {
        using var tree = await Tree(targetFramework, ownFunctionAndHost: false);
        using var broker = new FakeServiceBus();
        var written = Path.Combine(tree.Directory, "written.txt");
        await using var host = Start(tree, broker, written);
        await host.Until(() => broker.Created.Count == 2, Cancellation);
        await using var client = new ServiceBusClient(broker.ConnectionString);

        await Send(client, "payment.refused", "done");
        await host.Until(() => !broker.AllSettled.IsEmpty, Cancellation);

        await broker.AllSettled.Single().Outcome.Should().BeEqualTo("completed");
        await Read(written).Should().Contain("handled PaymentRefused done");
    }

    /// <summary>
    ///     The worker has another executor than LaunchPad's. The host would report a function that nothing runs as a success, so the application
    ///     doesn't start and no event is taken.
    /// </summary>
    [Test]
    [Category("RealTime")]
    public async Task Should_Not_Start_When_Nothing_Would_Run_The_Functions()
    {
        var tree = await Application(targetFramework);
        using var broker = new FakeServiceBus();
        await new ServiceBusAdministrationClient(broker.AdministrationConnectionString).CreateTopicAsync("payment.settled", Cancellation);
        await new ServiceBusAdministrationClient(broker.AdministrationConnectionString).CreateSubscriptionAsync("payment.settled", "billing", Cancellation);
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await Send(client, "payment.settled", "done");
        var written = Path.Combine(tree.Directory, $"{Guid.NewGuid():n}.txt");
        await using (var host = Start(tree, broker, written, ("OTHER_EXECUTOR", "true")))
        {
            // The host starts without functions then, and stops by itself. Until it has, it could still take the event.
            await host.Exit(Cancellation);
            await host.Output.Should().Contain("the worker doesn't use LaunchPad's executor");
        }

        await broker.AllSettled.IsEmpty.Should().BeTrue();

        // The application that does start gets the event, for the first time.
        await using var next = Start(tree, broker, written);
        await next.Until(() => !broker.AllSettled.IsEmpty, Cancellation);
        await broker.AllSettled.Single().DeliveryCount.Should().BeEqualTo(1);
        await Read(written).Should().Contain("handled PaymentSettled done");
    }

    private static FunctionsHost Start(SdkTree tree, FakeServiceBus broker, string written, params (string Name, string Value)[] settings) =>
        Start(tree, broker.ConnectionString, broker.AdministrationConnectionString, written, settings);

    internal static FunctionsHost Start(SdkTree tree, string connection, string administration, string written, params (string Name, string Value)[] settings) =>
        FunctionsHost.Start(
            Path.Combine(tree.Directory, "app", "bin", "Debug", tree.TargetFramework),
            new Dictionary<string, string>(settings.Select(setting => KeyValuePair.Create(setting.Name, setting.Value)))
            {
                ["ServiceBus"] = connection,
                ["ServiceBusAdministration"] = administration,
                ["WRITTEN"] = written,
                // As the application is told to when it starts without it.
                ["FUNCTIONS_ENABLE_DRAIN_ON_APP_STOPPING"] = "true",
            }
        );

    internal static string[] Read(string written) => File.Exists(written) ? File.ReadAllLines(written) : [];

    internal static Task Send(ServiceBusClient client, string topic, params string[] what) =>
        Send(client, topic, [.. what.Select(one => Message(topic, one, one is "unreadable" ? "null" : $$"""{"what":"{{( one is "invalid" ? "" : one )}}"}"""))]);

    private static async Task Send(ServiceBusClient client, string topic, params ServiceBusMessage[] messages)
    {
        await using var sender = client.CreateSender(topic);
        foreach (var message in messages) await sender.SendMessageAsync(message, Cancellation);
    }

    private static ServiceBusMessage Message(string topic, string id, string body, string? name = null) =>
        new(body)
        {
            MessageId = id,
            ApplicationProperties = { ["cloudEvents_id"] = id, ["cloudEvents_type"] = name ?? topic, ["traceparent"] = $"00-{Trace}-{Parent}-01" },
        };

    // One application for the tests that don't need one of their own: building it is most of what a test takes.
    private static readonly ConcurrentDictionary<string, Lazy<Task<SdkTree>>> _applications = new();

    internal static IEnumerable<Task<SdkTree>> Applications => _applications.Values.Select(application => application.Value);

    internal static Task<SdkTree> Application(string targetFramework) =>
        _applications.GetOrAdd(targetFramework, static framework => new(() => Tree(framework, ownFunctionAndHost: true))).Value;

    private static async Task<SdkTree> Tree(string targetFramework, bool ownFunctionAndHost)
    {
        var packed = await PackedSdk.Pack();
        var tree = new SdkTree(packed, targetFramework);
        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     .Property("RootNamespace", "Throwaway.Ledger")
                     .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework))
                     .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus", packed.Version);
        tree.AddProject("ledger", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "ledger", "Program.cs"), Ledger, Cancellation);

        var application = ProjectCreator
                         .Templates.SdkCsproj(sdk: "Azure.Functions.Sdk/1.1.0", targetFramework: targetFramework)
                         .Property("RootNamespace", HostPrograms.RootNamespace)
                         .ItemProjectReference("../ledger/ledger.csproj")
                         .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework))
                         .ItemPackageReference(Worker, Repository.PackageVersion(Worker, targetFramework))
                         .ItemPackageReference(Triggers, packed.Version);
        tree.AddProject("app", HostModel.None, application);
        var folder = Path.Combine(tree.Directory, "app");
        await File.WriteAllTextAsync(Path.Combine(folder, "Program.cs"), ownFunctionAndHost ? App : App.Replace("builder.Services.AddJsonTypeInfoResolver(BillingJson.Default);", "", StringComparison.Ordinal), Cancellation);
        if (ownFunctionAndHost) await File.WriteAllTextAsync(Path.Combine(folder, "Billing.cs"), Billing, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(folder, "host.json"), """{ "version": "2.0" }""", Cancellation);
        await tree.Build("app", Cancellation);
        return tree;
    }

    private const string App = """
        #nullable enable
        using System;
        using System.Diagnostics;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.Azure.Functions.Worker;
        using Microsoft.Azure.Functions.Worker.Builder;
        using Microsoft.Azure.Functions.Worker.Invocation;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Rocket.Surgery.LaunchPad.Events;
        using Throwaway;
        using Throwaway.Ledger;

        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = span => Written.Line($"span {span.OperationName} {span.TraceId} {span.ParentSpanId} {span.GetTagItem("messaging.servicebus.message.delivery_count")} {span.GetTagItem("launchpad.event.outcome")}"),
        };
        ActivitySource.AddActivityListener(listener);

        var builder = FunctionsApplication.CreateBuilder(args);
        builder.Services.AddJsonTypeInfoResolver(BillingJson.Default);
        builder.Services.Configure<AzureServiceBusOptions>(options =>
        {
            options.ConnectionString = Environment.GetEnvironmentVariable("ServiceBus");
            options.AdministrationConnectionString = Environment.GetEnvironmentVariable("ServiceBusAdministration");
            options.CreateTopics = true;
        });
        if (Environment.GetEnvironmentVariable("RETRY_DELAY") is { } delay) builder.Services.Configure<AzureServiceBusOptions>(options => options.RetryDelay = TimeSpan.Parse(delay));
        if (Environment.GetEnvironmentVariable("SLOW_START") is not null) builder.Services.AddHostedService<SlowStart>();
        if (Environment.GetEnvironmentVariable("OTHER_EXECUTOR") is not null)
        {
            ( (IHostApplicationBuilder)builder ).ConfigureContainer(
                new DefaultServiceProviderFactory(),
                services => services.AddSingleton<IFunctionExecutor, OtherExecutor>()
            );
        }

        using var host = await builder.ConfigureDovetail();
        await host.RunAsync();

        // As the executor the worker writes does with a function it doesn't know.
        public sealed class OtherExecutor : IFunctionExecutor
        {
            public ValueTask ExecuteAsync(FunctionContext context) => ValueTask.CompletedTask;
        }

        public sealed class SlowStart : IHostedService
        {
            public async Task StartAsync(CancellationToken cancellationToken)
            {
                await Task.Delay(TimeSpan.FromSeconds(6), cancellationToken);
                Written.Line("started");
            }

            public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        }
        """;

    private const string Billing = """
        #nullable enable
        using System;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Microsoft.Azure.Functions.Worker;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Validation;
        using Rocket.Surgery.LaunchPad.Validation.Rules;
        using Throwaway.Ledger;

        namespace Throwaway;

        [Event(Name = "payment.settled")]
        public record PaymentSettled(string What);

        // The context the build writes has the types of the referenced assemblies only.
        [JsonSerializable(typeof(PaymentSettled))]
        internal sealed partial class BillingJson : JsonSerializerContext;

        [EventHost(EventTransport.AzureServiceBus, Subscription = "billing", Inbox = false)]
        [Receives<PaymentSettled>]
        public static partial class PaymentEvents;

        public static partial class OnPaymentSettled
        {
            public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

            private static void Validate(IValidationBuilder<PaymentSettled> v) => v.Ensure(x => x.What).NotEmpty();

            private static async ValueTask<Outcome> Handle(Message message, CancellationToken cancellationToken)
            {
                Written.Line($"handled PaymentSettled {message.Event.What}");
                if (message.Event.What == "slow") await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
                if (message.Event.What == "hang" && Environment.GetEnvironmentVariable("HANG") is not null)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromMinutes(2), cancellationToken);
                    }
                    catch (OperationCanceledException)
                    {
                        Written.Line("stopped PaymentSettled hang");
                        throw;
                    }
                }

                return message.Event.What switch
                {
                    "retry" when message.DeliveryCount == 1 => new Retry { Reason = "later" },
                    "throw" when message.DeliveryCount == 1 => throw new InvalidOperationException("The database is away."),
                    "reject" => new Reject("No such payment") { Description = "It was never made." },
                    _ => new Done(),
                };
            }
        }

        public sealed class Own
        {
            [Function("Own")]
            public void Run([ServiceBusTrigger("by.hand", "hand", Connection = "ServiceBus")] string message) => Written.Line($"own {message}");
        }
        """;

    private const string Ledger = """
        #nullable enable
        using System;
        using System.IO;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Rocket.Surgery.LaunchPad.Events;

        namespace Throwaway.Ledger;

        [Event(Name = "payment.refused")]
        public record PaymentRefused(string What);

        [EventHost(EventTransport.AzureServiceBus, Subscription = "ledger", Inbox = false)]
        [Receives<PaymentRefused>]
        public static partial class LedgerEvents;

        public static partial class OnPaymentRefused
        {
            public sealed record Message(PaymentRefused Event) : Received<PaymentRefused>(Event);

            private static ValueTask<Outcome> Handle(Message message, CancellationToken cancellationToken)
            {
                Written.Line($"handled PaymentRefused {message.Event.What}");
                return ValueTask.FromResult<Outcome>(new Done());
            }
        }

        public static class Written
        {
            private static readonly Lock _lock = new();

            public static void Line(string line)
            {
                lock (_lock) File.AppendAllText(Environment.GetEnvironmentVariable("WRITTEN")!, line + "\n");
            }
        }
        """;
}

/// <summary>
///     The same application with a broker of its own (Floci's emulator of Service Bus), whose locks end.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
[NeedsFunctionsHost]
public class SdkFunctionsLockTests(string targetFramework)
{
    [ClassDataSource<ServiceBusEmulator>(Shared = SharedType.PerTestSession)]
    public required ServiceBusEmulator Emulator { get; init; }

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     The handler takes longer than the lock lasts, and so does the delay before a retry. The host is told not to renew any lock, so it is the
    ///     application that does. The lock is twice the shortest there is, so that a slow machine renews it in time.
    /// </summary>
    [Test]
    public async Task Should_Keep_The_Lock_While_It_Handles_And_Waits()
    {
        var administration = new ServiceBusAdministrationClient(Emulator.AdministrationConnectionString);
        // The application's own function has a trigger too. The host asks for a topic that doesn't exist again at once, hundreds of times a
        // second, which leaves too little time to renew a lock this short.
        await administration.CreateTopicAsync("by.hand", Cancellation);
        await administration.CreateSubscriptionAsync("by.hand", "hand", Cancellation);
        await administration.CreateTopicAsync("payment.settled", Cancellation);
        await administration.CreateSubscriptionAsync(new CreateSubscriptionOptions("payment.settled", "billing") { LockDuration = TimeSpan.FromSeconds(10) }, Cancellation);
        var tree = await SdkFunctionsTests.Application(targetFramework);
        var written = Path.Combine(tree.Directory, $"{Guid.NewGuid():n}.txt");
        await using var host = SdkFunctionsTests.Start(
            tree,
            Emulator.ConnectionString,
            Emulator.AdministrationConnectionString,
            written,
            ("RETRY_DELAY", "00:00:12"),
            ("AzureFunctionsJobHost__extensions__serviceBus__maxAutoLockRenewalDuration", "00:00:00")
        );
        await using var client = new ServiceBusClient(Emulator.ConnectionString);

        await SdkFunctionsTests.Send(client, "payment.settled", "slow", "retry");
        await host.Until(() => SdkFunctionsTests.Read(written).Count(line => line.StartsWith("span", StringComparison.Ordinal)) >= 3, Cancellation);

        // Which delivery it was, when there is one too many.
        TestContext.Current!.Output.WriteLine(host.Output);
        // One delivery of the slow one, and two of the other, the second after the delay.
        await SdkFunctionsTests.Read(written)
                               .Where(line => line.StartsWith("handled", StringComparison.Ordinal))
                               .Should()
                               .BeEquivalentTo(["handled PaymentSettled slow", "handled PaymentSettled retry", "handled PaymentSettled retry"]);
        await using var receiver = client.CreateReceiver("payment.settled", "billing");
        // Gone, and not only locked: a peek shows what is locked too.
        await ( await receiver.PeekMessageAsync(cancellationToken: Cancellation) is null ).Should().BeTrue();
        await using var deadLetters = client.CreateReceiver("payment.settled", "billing", new() { SubQueue = SubQueue.DeadLetter });
        await ( await deadLetters.PeekMessageAsync(cancellationToken: Cancellation) is null ).Should().BeTrue();
    }
}
