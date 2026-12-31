using System.Diagnostics;
using System.Globalization;
using System.Net.ServerSentEvents;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using Events.AzureServiceBus.Tests.Handlers;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     What the application publishes, read back from a subscription with the Service Bus client alone, as a service without LaunchPad does, and
///     what it receives itself.
/// </summary>
[ClassDataSource<PostgreSql, ServiceBusEmulator>(Shared = [SharedType.PerTestSession, SharedType.PerTestSession])]
// They share the topics and the subscription of one emulator, too.
[NotInParallel([nameof(Spans), nameof(ServiceBusEmulator)])]
public class ServiceBusEmulatorTests(PostgreSql postgreSql, ServiceBusEmulator emulator)
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Send_An_Event_Any_Client_Can_Read_In_The_Trace_Of_Its_Request()
    {
        using var spans = new Spans();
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

        // The next one is the next that is launched, and neither what was rolled back nor the same event again.
        var next = Guid.NewGuid();
        var nextTrace = await host.Launch(new(next, "40", LaunchWindow.Primary));
        await ( await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(60), Cancellation) ).Body.ToString().Should().Contain($"{next}");
        await host.StopAsync(Cancellation);
        await spans.All.Where(span => span.OperationName == "send RocketLaunched" && span.GetTagItem("messaging.system") is "servicebus").Select(span => span.TraceId).Should().BeEquivalentTo([trace, nextTrace]);
    }

    // One request, one publish: a service behind the topic and the application's own clients get the same event, in the trace of the request.
    [Test]
    public async Task Should_Reach_Service_Bus_And_The_Applications_Clients_Once_Committed()
    {
        using var spans = new Spans();
        await using var app = await Application.StartWeb(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString);
        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var receiver = await Subscribe(client, "RocketLaunched");
        using var http = app.GetTestClient();
        await using var stream = await http.GetStreamAsync(new Uri("/events/launch-stream", UriKind.Relative), Cancellation);
        await using var streamed = SseParser.Create(stream).EnumerateAsync(Cancellation).GetAsyncEnumerator(Cancellation);
        await using var hub = Hub(app);
        var called = Channel.CreateUnbounded<(JsonElement Event, JsonElement Attributes)>();
        hub.On<JsonElement, JsonElement>("RocketLaunched", (launched, attributes) => called.Writer.TryWrite((launched, attributes)));
        await hub.StartAsync(Cancellation);
        // The answer to a call, here an error, says that the hub knows the client.
        await Assert.That(async () => await hub.InvokeAsync("None", Cancellation)).Throws<HubException>();

        await Launch("rolled-back", rollBack: true);
        var trace = await Launch("39A", rollBack: false);

        // The first event each of them gets is the committed one, so the other never came.
        var message = await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(60), Cancellation);
        await streamed.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        var (pushed, sent) = await called.Reader.ReadAsync(Cancellation).AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await message.Body.ToString().Should().Contain("\"pad\":\"39A\"");
        await streamed.Current.Data.Should().BeEqualTo(message.Body.ToString());
        await pushed.GetRawText().Should().BeEqualTo(message.Body.ToString());
        await streamed.Current.EventId.Should().BeEqualTo(message.MessageId);
        await sent.GetProperty("id").GetString().Should().BeEqualTo(message.MessageId);
        await receiver.CompleteMessageAsync(message, Cancellation);

        // Nor does anything come twice: what each of them gets next is the next event.
        await Launch("40", rollBack: false);
        await ( await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(60), Cancellation) ).Body.ToString().Should().Contain("\"pad\":\"40\"");
        await streamed.MoveNextAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        await streamed.Current.Data.Should().Contain("\"pad\":\"40\"");
        await ( await called.Reader.ReadAsync(Cancellation).AsTask().WaitAsync(TimeSpan.FromSeconds(30), Cancellation) ).Event.GetProperty("pad").GetString().Should().BeEqualTo("40");
        await app.StopAsync(Cancellation);
        var publish = spans.All.Single(span => span.OperationName == "publish RocketLaunched" && span.TraceId == trace);
        await spans.All.Where(span => span.OperationName == "send RocketLaunched" && span.ParentSpanId == publish.SpanId)
                   .Select(span => (string)span.GetTagItem("messaging.system")!)
                   .Should().BeEquivalentTo(["servicebus", "server_sent_events", "signalr"]);
        await sent.GetProperty("traceparent").GetString().Should().BeEqualTo(publish.Id);

        async Task<ActivityTraceId> Launch(string pad, bool rollBack)
        {
            Activity.Current = null;
            using var request = new Activity("client") { ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start();
            using var message = new HttpRequestMessage(HttpMethod.Post, new Uri($"/launch/{pad}?rollBack={rollBack}", UriKind.Relative));
            // The test server's client doesn't send the trace itself.
            message.Headers.Add("traceparent", request.Id);
            using var response = await http.SendAsync(message, Cancellation);
            response.EnsureSuccessStatusCode();
            return request.TraceId;
        }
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

        await ( await Assert.That(async () => await sender.SendAsync([Event("1"), Event("2")], Cancellation)).Throws<ServiceBusException>() )!.Reason.Should().BeEqualTo(ServiceBusFailureReason.MessagingEntityNotFound);
    }

    // A request publishes an event, whose handler sends a request, which publishes an event a library handles.
    [Test]
    public async Task Should_Handle_What_It_Receives_In_The_Trace_Of_The_Original_Request()
    {
        using var spans = new Spans();
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString);
        var handling = host.Services.GetRequiredService<Handling>();
        var pad = $"39A-{Guid.NewGuid():n}";

        var trace = await host.Launch(new(Guid.NewGuid(), pad, LaunchWindow.Backup));
        var held = await Next(handling, handled => handled.Event is CountdownHeld { Reason: var reason } && reason.StartsWith(pad, StringComparison.Ordinal));
        await host.StopAsync(Cancellation);

        var launched = handling.All.Single(handled => handled.Event is RocketLaunched received && received.Pad == pad);
        await launched.Activity!.TraceId.Should().BeEqualTo(trace);
        await host.Services.GetRequiredService<Holds>().Requests.Any(activity => activity?.TraceId == trace).Should().BeTrue();
        await held.Activity!.TraceId.Should().BeEqualTo(trace);
        await launched.Message.Source.Should().BeEqualTo("/Launch.Control");

        Activity Span(string name) => spans.All.Single(span => span.OperationName == name && span.TraceId == trace && span.GetTagItem("messaging.system") is null or "servicebus");
        var process = Span("process RocketLaunched");
        await process.ParentSpanId.Should().BeEqualTo(Span("publish RocketLaunched").SpanId);
        await process.GetTagItem("messaging.message.id").Should().BeEqualTo(launched.Message.Id);
        await process.GetTagItem("messaging.servicebus.message.delivery_count").Should().BeEqualTo(1);
        await process.GetTagItem("launchpad.event.outcome").Should().BeEqualTo("done");
        await Span("process countdown.held").ParentSpanId.Should().BeEqualTo(Span("publish CountdownHeld").SpanId);
    }

    [Test]
    public async Task Should_Leave_What_Fails_Every_Time_To_The_Dead_Letter_Queue_Of_The_Broker()
    {
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString, options => options.RetryDelay = TimeSpan.Zero);
        var (failing, rejected) = (Guid.NewGuid(), Guid.NewGuid());
        host.Services.GetRequiredService<Handling>().Answer = (handled, _) => handled.Event switch
        {
            RocketLaunched launched when launched.RocketId == failing => throw new InvalidOperationException("The database is away."),
            RocketLaunched launched when launched.RocketId == rejected => Task.FromResult<Outcome>(new Reject("No such pad") { Description = "It was never built." }),
            _ => Task.FromResult<Outcome>(new Done()),
        };

        await host.Launch(new(failing, "39A", LaunchWindow.Primary));
        await host.Launch(new(rejected, "39Z", LaunchWindow.Primary));

        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var deadLetters = client.CreateReceiver("RocketLaunched", "launch-control", new() { SubQueue = SubQueue.DeadLetter });
        var found = new Dictionary<Guid, ServiceBusReceivedMessage>();
        while (found.Count < 2)
        {
            var message = await deadLetters.ReceiveMessageAsync(TimeSpan.FromSeconds(30), Cancellation) ?? throw new TimeoutException($"Only {found.Count} events are in the dead-letter queue.");
            foreach (var rocket in new[] { failing, rejected }.Where(rocket => message.Body.ToString().Contains(rocket.ToString(), StringComparison.Ordinal))) found.Add(rocket, message);
            await deadLetters.CompleteMessageAsync(message, Cancellation);
        }

        await found[failing].DeadLetterReason.Should().BeEqualTo("MaxDeliveryCountExceeded");
        await found[failing].ApplicationProperties["launchpad_retryReason"].Should().BeEqualTo("System.InvalidOperationException");
        await host.Services.GetRequiredService<Handling>().All.Count(handled => handled.Event is RocketLaunched launched && launched.RocketId == failing).Should().BeEqualTo(10);
        await found[rejected].DeadLetterReason.Should().BeEqualTo("No such pad");
        await found[rejected].DeadLetterErrorDescription.Should().BeEqualTo("It was never built.");
        await host.StopAsync(Cancellation);
    }

    // Only the broker can tell such messages apart, and the inbox needs them to be: with the same ID for each delivery of one, and another in a
    // subscription that was made again, whose sequence numbers start again too.
    [Test]
    public async Task Should_Give_Events_Without_An_ID_One_Of_Their_Own()
    {
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString, options => options.RetryDelay = TimeSpan.Zero);
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => Task.FromResult<Outcome>(handled.Message.DeliveryCount == 1 ? new Retry() : new Done());
        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var sender = client.CreateSender("countdown.held");
        for (var i = 0; i < 2; i++)
        {
            await sender.SendMessageAsync(new("{\"reason\":\"anonymous\"}") { ApplicationProperties = { ["cloudEvents_type"] = "countdown.held" } }, Cancellation);
        }

        while (handling.All.Count(handled => handled.Event is CountdownHeld { Reason: "anonymous" }) < 4) await handling.Next();
        await host.StopAsync(Cancellation);

        var ids = handling.All.Where(handled => handled.Event is CountdownHeld { Reason: "anonymous" }).Select(handled => handled.Message.Id).ToArray();
        await ids.Length.Should().BeEqualTo(4);
        await ids.Distinct().Count().Should().BeEqualTo(2);
        await ids.All(id => id.Split('@') is [_, var enqueued] && DateTime.TryParse(enqueued, CultureInfo.InvariantCulture, out _)).Should().BeTrue();
    }

    // The wait is twice as long as the lock lasts. An instance that lost the lock would get the event again before the wait is over.
    [Test]
    public async Task Should_Keep_The_Lock_Of_What_Waits()
    {
        await SubscribeWithAShortLock();
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString, options => options.RetryDelay = TimeSpan.FromSeconds(13));
        var handling = host.Services.GetRequiredService<Handling>();
        List<(int DeliveryCount, DateTimeOffset Time)> deliveries = [];
        handling.Answer = (handled, _) =>
        {
            if (handled.Event is not RocketLaunched) return Task.FromResult<Outcome>(new Done());
            deliveries.Add((handled.Message.DeliveryCount, DateTimeOffset.UtcNow));
            return Task.FromResult<Outcome>(handled.Message.DeliveryCount == 1 ? new Retry() : new Done());
        };

        await host.Launch(new(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await Next(handling, handled => handled is { Event: RocketLaunched, Message.DeliveryCount: 2 });
        await host.StopAsync(Cancellation);

        await deliveries.Select(delivery => delivery.DeliveryCount).Should().BeEquivalentTo([1, 2]);
        await ( deliveries[1].Time - deliveries[0].Time ).Should().BeGreaterThan(TimeSpan.FromSeconds(12.5));
    }

    // The handler takes twice as long as the lock lasts, and the application is told to stop in the meantime.
    [Test]
    [Category("RealTime")]
    public async Task Should_Keep_The_Lock_Of_What_It_Handles_While_It_Stops()
    {
        await SubscribeWithAShortLock();
        using var host = await Application.Start(postgreSql, emulator.ConnectionString, emulator.AdministrationConnectionString);
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = async (handled, cancellationToken) =>
        {
            if (handled.Event is RocketLaunched) await Task.Delay(TimeSpan.FromSeconds(12), cancellationToken);
            return new Done();
        };
        await host.Launch(new(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await Next(handling, handled => handled.Event is RocketLaunched);

        await host.StopAsync(Cancellation);

        await handling.All.Count(handled => handled.Event is RocketLaunched).Should().BeEqualTo(1);
        await using var client = new ServiceBusClient(emulator.ConnectionString);
        await using var receiver = client.CreateReceiver("RocketLaunched", "launch-control");
        // It is gone, and not only locked: a peek shows what is locked too.
        await ( await receiver.PeekMessageAsync(cancellationToken: Cancellation) is null ).Should().BeTrue();
    }

    private async Task SubscribeWithAShortLock()
    {
        var administration = new ServiceBusAdministrationClient(emulator.AdministrationConnectionString);
        if (!await administration.TopicExistsAsync("RocketLaunched", Cancellation)) await administration.CreateTopicAsync("RocketLaunched", Cancellation);
        if (await administration.SubscriptionExistsAsync("RocketLaunched", "launch-control", Cancellation)) await administration.DeleteSubscriptionAsync("RocketLaunched", "launch-control", Cancellation);
        await administration.CreateSubscriptionAsync(new CreateSubscriptionOptions("RocketLaunched", "launch-control") { LockDuration = TimeSpan.FromSeconds(6) }, Cancellation);
    }

    private static async Task<Handled> Next(Handling handling, Func<Handled, bool> expected)
    {
        while (true)
        {
            await handling.Next(60);
            if (handling.All.FirstOrDefault(expected) is { } handled) return handled;
        }
    }

    private static HubConnection Hub(WebApplication app)
    {
        var server = app.GetTestServer();
        return new HubConnectionBuilder().WithUrl(new Uri(server.BaseAddress, "/events/launch-updates"), HttpTransportType.LongPolling, options => options.HttpMessageHandlerFactory = _ => server.CreateHandler()).Build();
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
