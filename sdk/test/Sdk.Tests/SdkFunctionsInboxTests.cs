using Azure.Messaging.ServiceBus;

using Events.AzureServiceBus.Tests;
using Events.AzureServiceBus.Tests.Broker;

using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     An Azure Functions application with a database, built from the packed packages, handles each event once in the real Functions host: the
///     SDK adds the inbox beside the triggers, and nothing is set up for it. <c>InboxTransactionTests</c> of <c>Events.EntityFramework.Tests</c> has every
///     way a transaction can end.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway project.</param>
[TargetFrameworks]
[NeedsFunctionsHost]
[NeedsDocker]
public class SdkFunctionsInboxTests(string targetFramework)
{
    private const string Payments = "SELECT \"What\" FROM \"Payments\"";
    private const string Inbox = "SELECT \"EventId\" FROM \"LaunchPadInbox\"";

    [ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
    public required PostgreSql Database { get; init; }

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Handle_Each_Event_Once_And_Clean_The_Inbox_When_It_Starts()
    {
        using var tree = await Tree();
        using var broker = new FakeServiceBus();
        var database = $"test_{Guid.NewGuid():n}";
        var written = Path.Combine(tree.Directory, "written.txt");
        await using var client = new ServiceBusClient(broker.ConnectionString);
        string[] handled = ["handled done 1", "handled retry 1", "handled retry 2", "handled throw 1", "handled throw 2", "handled reject 1", "handled next 1"];

        await using (var host = Start())
        {
            await host.Until(() => broker.Created.Count >= 3, Cancellation);
            // Two copies at once, and one when the event was handled.
            await SdkFunctionsTests.Send(client, "payment.settled", "done", "done", "retry", "throw", "reject");
            await host.Until(() => broker.AllSettled.Count >= 7 && Receipts().Length >= 3, Cancellation);
            await SdkFunctionsTests.Send(client, "payment.settled", "done");
            await host.Until(() => broker.AllSettled.Count >= 8, Cancellation);
            // What comes next is the next event and its receipt, so nothing was sent a second time, or for what was rolled back.
            await SdkFunctionsTests.Send(client, "payment.settled", "next");
            await host.Until(() => broker.AllSettled.Count >= 9 && Receipts().Any(receipt => receipt.Contains("next", StringComparison.Ordinal)), Cancellation);

            await host.Interrupt(Cancellation);
        }

        await broker.AllSettled.Select(settled => $"{settled.MessageId} {settled.DeliveryCount} {settled.Outcome}")
                    .Should()
                    .BeEquivalentTo(["done 1 completed", "done 1 completed", "done 1 completed", "retry 1 abandoned", "retry 2 completed", "throw 1 abandoned", "throw 2 completed", "reject 1 dead-lettered", "next 1 completed"]);
        await Handled().Should().BeEquivalentTo(handled);
        await SdkFunctionsTests.Read(written).Count(line => line == "repeated done").Should().BeEqualTo(2);
        // What the handler saved and published in a delivery that was rolled back is gone with it.
        await ( await Query(Payments) ).Should().BeEquivalentTo(["done", "retry", "throw", "next"]);
        await Receipts().Should().BeEquivalentTo(["""{"what":"done"}""", """{"what":"retry"}""", """{"what":"throw"}""", """{"what":"next"}"""]);
        await ( await Query(Inbox) ).Should().BeEquivalentTo(["done", "retry", "throw", "next"]);

        // Azure stopped the application, and an event starts it again after more than the seven days the inbox remembers one.
        await Query("UPDATE \"LaunchPadInbox\" SET \"HandledAt\" = now() - interval '8 days' WHERE \"EventId\" = 'done'");
        await using var next = Start();
        await SdkFunctionsTests.Send(client, "payment.settled", "retry");
        await next.Until(() => broker.AllSettled.Count >= 10, Cancellation);
        var inbox = await Query(Inbox);
        for (var i = 0; i < 100 && inbox.Contains("done"); i++)
        {
            await Task.Delay(100, Cancellation);
            inbox = await Query(Inbox);
        }

        // It remembers the others, and has deleted the old one without a timer.
        await broker.AllSettled.Last().Outcome.Should().BeEqualTo("completed");
        await Handled().Should().BeEquivalentTo(handled);
        await inbox.Should().BeEquivalentTo(["retry", "throw", "next"]);

        FunctionsHost Start() =>
            SdkFunctionsTests.Start(tree, broker.ConnectionString, broker.AdministrationConnectionString, written, ("DATABASE", Database.ConnectionString(database)));

        Task<string[]> Query(string sql) => Database.Query(database, sql, Cancellation);

        string[] Receipts() => [.. broker.Messages.Where(message => message.Topic == "receipt.made").Select(message => message.Body)];

        string[] Handled() => [.. SdkFunctionsTests.Read(written).Where(line => line.StartsWith("handled", StringComparison.Ordinal))];
    }

    private async Task<SdkTree> Tree()
    {
        const string worker = "Microsoft.Azure.Functions.Worker";
        const string npgsql = "Npgsql.EntityFrameworkCore.PostgreSQL";
        var packed = await PackedSdk.Pack();
        var tree = new SdkTree(packed, targetFramework);
        var application = ProjectCreator
                         .Templates.SdkCsproj(sdk: "Azure.Functions.Sdk/1.1.0", targetFramework: targetFramework)
                         .Property("RootNamespace", HostModelShape.RootNamespace)
                         .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework))
                         .ItemPackageReference(npgsql, Repository.PackageVersion(npgsql, targetFramework))
                         .ItemPackageReference(worker, Repository.PackageVersion(worker, targetFramework))
                         .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions", packed.Version)
                         // its handler publishes an event
                         .ItemPackageReference("Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus", packed.Version);
        tree.AddProject("app", HostModel.None, application);
        var folder = Path.Combine(tree.Directory, "app");
        await File.WriteAllTextAsync(Path.Combine(folder, "Program.cs"), App, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(folder, "host.json"), """{ "version": "2.0" }""", Cancellation);
        await tree.Build("app", Cancellation);
        return tree;
    }

    private const string App = """
        #nullable enable
        using System;
        using System.Diagnostics;
        using System.IO;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using Keryx;
        using Microsoft.Azure.Functions.Worker.Builder;
        using Microsoft.EntityFrameworkCore;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
        using Rocket.Surgery.LaunchPad.Events;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = span =>
            {
                if (span.GetTagItem("launchpad.event.repeated") is not null) Written.Line($"repeated {span.GetTagItem("messaging.message.id")}");
            },
        };
        ActivitySource.AddActivityListener(listener);

        var builder = FunctionsApplication.CreateBuilder(args);
        builder.Services.AddJsonTypeInfoResolver(BillingJson.Default);
        builder.Services.AddDbContext<BillingContext>(options => options.UseNpgsql(Environment.GetEnvironmentVariable("DATABASE")));
        builder.Services.Configure<AzureServiceBusOptions>(options =>
        {
            options.ConnectionString = Environment.GetEnvironmentVariable("ServiceBus");
            options.AdministrationConnectionString = Environment.GetEnvironmentVariable("ServiceBusAdministration");
            options.CreateTopics = true;
        });
        using var host = await builder.ConfigureDovetail();
        await using (var scope = host.Services.CreateAsyncScope()) await scope.ServiceProvider.GetRequiredService<BillingContext>().Database.EnsureCreatedAsync();
        await host.RunAsync();

        namespace Throwaway
        {
            [Event(Name = "payment.settled")]
            public record PaymentSettled(string What);

            [Event(Name = "receipt.made")]
            public record ReceiptMade(string What);

            [JsonSerializable(typeof(PaymentSettled))]
            [JsonSerializable(typeof(ReceiptMade))]
            internal sealed partial class BillingJson : JsonSerializerContext;

            [EventHost(EventTransport.AzureServiceBus, Subscription = "billing")]
            [Receives<PaymentSettled>]
            [Sends<ReceiptMade>]
            public static partial class PaymentEvents;

            public sealed class Payment
            {
                public Guid Id { get; set; }
                public required string What { get; set; }
            }

            public sealed class BillingContext(DbContextOptions<BillingContext> options) : DbContext(options)
            {
                public DbSet<Payment> Payments => Set<Payment>();
            }

            public static partial class OnPaymentSettled
            {
                public sealed record Message(PaymentSettled Event) : Received<PaymentSettled>(Event);

                private static async ValueTask<Outcome> Handle(Message message, BillingContext context, IEventPublisher events, CancellationToken cancellationToken)
                {
                    var what = message.Event.What;
                    Written.Line($"handled {what} {message.DeliveryCount}");
                    context.Payments.Add(new() { Id = Guid.NewGuid(), What = what });
                    await events.PublishAsync(new ReceiptMade(what), cancellationToken: cancellationToken);
                    await context.SaveChangesAsync(cancellationToken);
                    return what switch
                    {
                        "retry" when message.DeliveryCount == 1 => new Retry { Reason = "later" },
                        "throw" when message.DeliveryCount == 1 => throw new InvalidOperationException("The bank is away."),
                        "reject" => new Reject("No such payment"),
                        _ => new Done(),
                    };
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
        }
        """;
}
