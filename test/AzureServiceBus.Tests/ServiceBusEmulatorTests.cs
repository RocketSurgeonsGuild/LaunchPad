using System.Diagnostics;
using System.Text;

using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events;

using ServerSentEvents.Tests.Contracts;

namespace AzureServiceBus.Tests;

/// <summary>
///     What the application publishes, read back from a subscription with the Service Bus client alone, as a service without LaunchPad does.
/// </summary>
[NeedsServiceBusEmulator]
[ClassDataSource<PostgreSql, ServiceBusEmulator>(Shared = [SharedType.PerTestSession, SharedType.PerTestSession])]
[NotInParallel]
public class ServiceBusEmulatorTests(PostgreSql postgreSql, ServiceBusEmulator emulator)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_An_Event_Any_Client_Can_Read_In_The_Trace_Of_Its_Request()
    {
        var spans = new System.Collections.Concurrent.ConcurrentQueue<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == EventsInstrumentation.Name,
            Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Enqueue,
        };
        ActivitySource.AddActivityListener(listener);
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString);
        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var receiver = await Subscribe(client, "RocketLaunched");
        var rocket = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        await host.Launch(new(Guid.NewGuid(), "rolled back", LaunchWindow.Primary), rollBack: true);
        var trace = await host.Launch(new(rocket, "39A", LaunchWindow.Backup));

        var message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(60), Cancellation);
        await message.Body.ToString().Should().BeEqualTo($$"""{"rocketId":"{{rocket}}","pad":"39A","window":"backup"}""");
        await message.ContentType.Should().BeEqualTo("application/json");
        await message.Subject.Should().BeEqualTo("RocketLaunched");
        var properties = message.ApplicationProperties;
        await properties["cloudEvents_specversion"].Should().BeEqualTo("1.0");
        await properties["cloudEvents_id"].Should().BeEqualTo(message.MessageId);
        await properties["cloudEvents_type"].Should().BeEqualTo("RocketLaunched");
        await properties["cloudEvents_source"].Should().BeEqualTo("/Launch.Control");
        await ( properties["cloudEvents_time"] is DateTime time && time.ToUniversalTime() > before.UtcDateTime ).Should().BeTrue();
        await properties["tracestate"].Should().BeEqualTo("vendor=value");
        await properties["cloudEvents_traceparent"].Should().BeEqualTo(properties["traceparent"]);
        await properties["Diagnostic-Id"].Should().BeEqualTo(properties["traceparent"]);
        await ActivityContext.Parse((string)properties["traceparent"], null).TraceId.Should().BeEqualTo(trace);
        await receiver.CompleteMessageAsync(message, Cancellation);

        // Nothing else comes: neither what was rolled back nor the same event again.
        await ( await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(3), Cancellation) is null ).Should().BeTrue();
        await host.StopAsync(Cancellation);
        await spans.Single(span => span.OperationName == "send RocketLaunched" && span.GetTagItem("messaging.system") is "servicebus").TraceId.Should().BeEqualTo(trace);
    }

    // What a listener in the tests can't prove: that the namespace takes a batch, and what it says about an event that is too large.
    [Test]
    public async Task Should_Send_A_Batch_And_Refuse_What_Is_Too_Large()
    {
        await using var services = await Topic("batches");
        var sender = AzureServiceBusEventSender.Create(services, "batches");
        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var receiver = await Subscribe(client, "batches");

        await ( await sender.SendAsync([Event("1"), Event("2"), Event("3", 2 * 1024 * 1024)], Cancellation) ).Should().BeEqualTo(2);
        await Assert.That(async () => await sender.SendAsync([Event("3", 2 * 1024 * 1024)], Cancellation)).Throws<EventRefusedException>();

        var ids = new List<string>();
        while (ids.Count < 2) ids.AddRange(( await receiver.ReceiveMessagesAsync(2, TimeSpan.FromSeconds(30), Cancellation) ).Select(message => message.MessageId));
        await ids.Should().BeEquivalentTo(["1", "2"]);
    }

    [Test]
    public async Task Should_Not_Blame_An_Event_For_A_Missing_Topic()
    {
        await using var services = Services("missing", createTopics: false);
        var sender = AzureServiceBusEventSender.Create(services, "missing");

        await Assert.That(async () => await sender.SendAsync([Event("1"), Event("2")], Cancellation)).Throws<Exception>().And.IsNotTypeOf<EventRefusedException>();
    }

    private async Task<ServiceBusReceiver> Subscribe(ServiceBusClient client, string topic)
    {
        var subscription = $"test-{Guid.NewGuid():n}"[..20];
        await new ServiceBusAdministrationClient(emulator.AdministrationConnectionString).CreateSubscriptionAsync(topic, subscription, Cancellation);
        return client.CreateReceiver(topic, subscription);
    }

    private async Task<ServiceProvider> Topic(string name)
    {
        var services = Services(name, createTopics: true);
        // Twice, as an application that starts again.
        for (var i = 0; i < 2; i++)
        {
            foreach (var service in services.GetServices<IHostedService>()) await service.StartAsync(Cancellation);
        }

        return services;
    }

    private ServiceProvider Services(string topic, bool createTopics)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { ApplicationName = "Launch.Control" });
        builder.Services.AddAzureServiceBusTopic(topic);
        builder.Services.AddSingleton(
            Options.Create(
                new AzureServiceBusOptions
                {
                    ConnectionString = emulator.ConnectionString,
                    AdministrationConnectionString = emulator.AdministrationConnectionString,
                    CreateTopics = createTopics,
                }
            )
        );
        return builder.Services.BuildServiceProvider();
    }

    private static OutgoingEvent Event(string id, int size = 0) =>
        new() { Id = id, Name = "batches", Time = DateTimeOffset.UtcNow, Content = Encoding.UTF8.GetBytes($$"""{"id":"{{id}}{{new string('x', size)}}"}""") };
}
