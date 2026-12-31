using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Amqp;
using Amqp.Framing;
using Amqp.Listener;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     What an event is on the wire, and what the sender makes of everything that can go wrong with a topic.
/// </summary>
public class AzureServiceBusEventSenderTests
{
    private const string TraceParent = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_A_CloudEvent_Any_Client_Can_Read()
    {
        using var broker = new FakeServiceBus();
        await using var services = Services(broker);

        await Sender(services).SendAsync([Event("1") with { TraceParent = TraceParent, TraceState = "vendor=value" }], Cancellation);

        var message = broker.Messages.Single();
        await message.Topic.Should().BeEqualTo("rocket.launched");
        await message.MessageId.Should().BeEqualTo("1");
        await message.Subject.Should().BeEqualTo("rocket.launched");
        await message.ContentType.Should().BeEqualTo("application/json");
        await message.Body.Should().BeEqualTo("""{"pad":"1"}""");
        await message.Properties.Should().BeEquivalentTo(
            new Dictionary<string, object>
            {
                ["cloudEvents_specversion"] = "1.0",
                ["cloudEvents_id"] = "1",
                ["cloudEvents_type"] = "rocket.launched",
                ["cloudEvents_source"] = "/Launch%20Control",
                // AMQP's own timestamp, in UTC.
                ["cloudEvents_time"] = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                ["cloudEvents_traceparent"] = TraceParent,
                ["cloudEvents_tracestate"] = "vendor=value",
                ["traceparent"] = TraceParent,
                ["tracestate"] = "vendor=value",
                ["Diagnostic-Id"] = TraceParent,
            }
        );
    }

    [Test]
    public async Task Should_Send_Many_Events_At_Once()
    {
        using var broker = new FakeServiceBus();
        await using var services = Services(broker);

        await ( await Sender(services).SendAsync([.. Enumerable.Range(0, 50).Select(i => Event($"{i}"))], Cancellation) ).Should().BeEqualTo(50);

        await broker.Transfers.Should().BeEqualTo(1);
        await broker.Messages.Select(message => message.MessageId).Should().BeEquivalentTo(Enumerable.Range(0, 50).Select(i => $"{i}"), CollectionOrdering.Matching);
        await broker.Messages.All(message => message.Properties["cloudEvents_id"].Equals(message.MessageId)).Should().BeTrue();
    }

    [Test]
    public async Task Should_Send_As_Many_As_Fit()
    {
        using var broker = new FakeServiceBus();
        await using var services = Services(broker);

        var sent = await Sender(services).SendAsync([.. Enumerable.Range(0, 10).Select(i => Event($"{i}", 60 * 1024))], Cancellation);

        await sent.Should().BeEqualTo(4);
        await broker.Messages.Count.Should().BeEqualTo(4);
    }

    // Only the event itself is refused, and only when it is the first: the ones before it go first.
    [Test]
    public async Task Should_Refuse_An_Event_That_Is_Too_Large()
    {
        using var broker = new FakeServiceBus();
        await using var services = Services(broker);
        var sender = Sender(services);

        await ( await sender.SendAsync([Event("1"), Event("2", 300 * 1024), Event("3")], Cancellation) ).Should().BeEqualTo(1);
        await Assert.That(async () => await sender.SendAsync([Event("2", 300 * 1024), Event("3")], Cancellation)).Throws<EventRefusedException>();
        await Assert.That(async () => await sender.SendAsync([Event("2", 300 * 1024)], Cancellation)).Throws<EventRefusedException>();

        await broker.Messages.Select(message => message.MessageId).Should().BeEquivalentTo(["1"]);
    }

    // A topic can take less than its link says. A batch that is refused says nothing about any one of its events.
    [Test]
    public async Task Should_Send_The_First_Event_Alone_When_A_Batch_Is_Refused()
    {
        using var broker = new FakeServiceBus();
        broker.Refuse = size => size > 20 * 1024 ? new Error("amqp:link:message-size-exceeded") : null;
        await using var services = Services(broker);

        await ( await Sender(services).SendAsync([Event("1", 15 * 1024), Event("2", 15 * 1024)], Cancellation) ).Should().BeEqualTo(1);

        await broker.Messages.Select(message => message.MessageId).Should().BeEquivalentTo(["1"]);
    }

    // The namespace calls a topic that isn't there a permanent error, but it is there once somebody deploys it.
    [Test]
    [Arguments("amqp:not-found", ServiceBusFailureReason.MessagingEntityNotFound)]
    [Arguments("amqp:resource-limit-exceeded", ServiceBusFailureReason.QuotaExceeded)]
    [Arguments("com.microsoft:server-busy", ServiceBusFailureReason.ServiceBusy)]
    [Arguments("amqp:internal-error", ServiceBusFailureReason.GeneralError)]
    public async Task Should_Not_Blame_An_Event_For_The_Topic(string error, ServiceBusFailureReason reason)
    {
        using var broker = new FakeServiceBus();
        broker.Refuse = _ => new Error(error) { Description = error };
        await using var services = Services(broker);

        await ( await Assert.That(async () => await Sender(services).SendAsync([Event("1")], Cancellation)).Throws<ServiceBusException>() )!.Reason.Should().BeEqualTo(reason);

        // It was the topic's answer that was thrown, and not a connection that failed.
        await broker.Transfers.Should().BeEqualTo(1);
        await broker.Messages.Should().BeEmpty();
    }

    // The client has another exception for this one.
    [Test]
    public async Task Should_Not_Blame_An_Event_For_A_Topic_It_May_Not_Send_To()
    {
        using var broker = new FakeServiceBus();
        broker.Refuse = _ => new Error("amqp:unauthorized-access");
        await using var services = Services(broker);

        await Assert.That(async () => await Sender(services).SendAsync([Event("1")], Cancellation)).Throws<UnauthorizedAccessException>();

        await broker.Transfers.Should().BeEqualTo(1);
        await broker.Messages.Should().BeEmpty();
    }

    // Two brokers on one port would share the connections between them, so that one takes what the other was told to refuse.
    [Test]
    public async Task Should_Test_With_A_Broker_That_Has_Its_Port_Alone()
    {
        using var broker = new FakeServiceBus();
        var port = ServiceBusConnectionStringProperties.Parse(broker.ConnectionString).Endpoint.Port;

        await Assert.That(() => new ContainerHost(new Address("127.0.0.1", port, scheme: "amqp")).Open()).Throws<SocketException>();
    }

    [Test]
    public async Task Should_Send_Once_The_Topic_Exists()
    {
        using var broker = new FakeServiceBus { Existing = [] };
        await using var services = Services(broker);
        var sender = Sender(services);

        await ( await Assert.That(async () => await sender.SendAsync([Event("1")], Cancellation)).Throws<ServiceBusException>() )!.Reason.Should().BeEqualTo(ServiceBusFailureReason.MessagingEntityNotFound);
        broker.Existing.Add("rocket.launched");
        await sender.SendAsync([Event("1")], Cancellation);

        await broker.Messages.Count.Should().BeEqualTo(1);
    }

    // The client's own settings would wait two minutes, and the outbox's lease would be over.
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    public async Task Should_Give_Up_In_Time(int events)
    {
        using var broker = new FakeServiceBus();
        await using var services = Services(broker, options => options.SendTimeout = TimeSpan.FromSeconds(5));
        var sender = Sender(services);
        // Connects first, which alone can take a busy machine a second.
        await sender.SendAsync([Event("first")], Cancellation);
        broker.Hang = true;

        var late = await Assert.That(async () => await sender.SendAsync([.. Enumerable.Range(0, events).Select(i => Event($"{i}"))], Cancellation).AsTask().WaitAsync(Wait.Limit, Cancellation)).Throws<TimeoutException>();

        // Its own limit, and not that of this test.
        await late!.Message.Should().Contain("within 00:00:05");
        await sender.MaxSendDuration.Should().BeEqualTo(TimeSpan.FromSeconds(25));
        await Wait.Until(() => broker.Transfers == 2, Cancellation);
    }

    [Test]
    public async Task Should_Give_Up_In_Time_When_Nothing_Listens()
    {
        await using var services = Services(
            null,
            options =>
            {
                // A port that was only free a moment ago can be another test's broker by now; nothing is given this one.
                options.ConnectionString = FakeServiceBus.ConnectionStringFor(1);
                options.SendTimeout = TimeSpan.FromSeconds(1);
            }
        );

        var failure = await Assert.That(async () => await Sender(services).SendAsync([Event("1"), Event("2")], Cancellation).AsTask().WaitAsync(Wait.Limit, Cancellation)).Throws<Exception>();

        // Whichever comes first: that nothing listens, or that the time is over.
        await ( failure is ServiceBusException || failure!.Message.Contains("within 00:00:01", StringComparison.Ordinal) ).Should().BeTrue();
    }

    [Test]
    [NotInParallel]
    public async Task Should_Trace_Each_Event_Of_A_Batch_In_Its_Own_Trace()
    {
        using var spans = new Spans();
        using var broker = new FakeServiceBus();
        await using var services = Services(broker);
        var other = TraceParent.Replace("0af7", "1bf7", StringComparison.Ordinal);

        using (new Activity("the outbox").Start())
        {
            await Sender(services).SendAsync([Event("1") with { TraceParent = TraceParent }, Event("2") with { TraceParent = other }], Cancellation);
        }

        await spans.All.Select(span => span.TraceId.ToString()).Should().BeEquivalentTo([TraceParent.Split('-')[1], other.Split('-')[1]]);
        await spans.All.Select(span => span.GetTagItem("messaging.system")).Distinct().Single().Should().BeEqualTo("servicebus");
        await spans.All.Select(span => span.GetTagItem("messaging.destination.name")).Distinct().Single().Should().BeEqualTo("rocket.launched");
        // What a receiver continues is the publish, which is stored with the event, and not a span this instance may never have ended.
        await broker.Messages.Select(message => message.Properties["traceparent"]).Should().BeEquivalentTo(new object[] { TraceParent, other });
    }

    [Test]
    public async Task Should_Create_The_Topics_That_Are_Missing()
    {
        using var broker = new FakeServiceBus();
        for (var i = 0; i < 2; i++)
        {
            using var host = Application(broker, options => options.CreateTopics = true).Build();
            await host.StartAsync(Cancellation);
        }

        await broker.Created.Should().BeEquivalentTo(["rocket.launched", "rocket.landed"]);
    }

    [Test]
    public async Task Should_Not_Create_Topics_Unless_Told_To()
    {
        using var broker = new FakeServiceBus();
        using var host = Application(broker).Build();

        await host.StartAsync(Cancellation);

        await broker.Created.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_What_Is_Not_Configured()
    {
        await using var services = Application(null).Services.BuildServiceProvider();

        var thrown = await Assert.That(() => Sender(services)).Throws<InvalidOperationException>();

        await thrown!.Message.Should().Contain("FullyQualifiedNamespace").And.Contain("ConnectionString");
    }

    private static AzureServiceBusEventSender Sender(IServiceProvider services) => AzureServiceBusEventSender.Create(services, "rocket.launched");

    private static ServiceProvider Services(FakeServiceBus? broker, Action<AzureServiceBusOptions>? configure = null) => Application(broker, configure).Services.BuildServiceProvider();

    private static HostApplicationBuilder Application(FakeServiceBus? broker, Action<AzureServiceBusOptions>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new() { ApplicationName = "Launch Control" });
        builder.Services.AddAzureServiceBusTopic("rocket.launched").AddAzureServiceBusTopic("rocket.launched").AddAzureServiceBusTopic("rocket.landed");
        builder.Services.Configure<AzureServiceBusOptions>(
            options =>
            {
                options.ConnectionString = broker?.ConnectionString;
                options.AdministrationConnectionString = broker?.AdministrationConnectionString;
                configure?.Invoke(options);
            }
        );
        return builder;
    }

    private static OutgoingEvent Event(string id, int size = 0) =>
        new()
        {
            Id = id,
            Name = "rocket.launched",
            Time = new(2026, 1, 2, 5, 4, 5, TimeSpan.FromHours(2)),
            Content = Encoding.UTF8.GetBytes($$"""{"pad":"{{id}}{{new string('x', size)}}"}"""),
        };
}
