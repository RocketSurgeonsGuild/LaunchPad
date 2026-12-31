using System.Collections.Concurrent;
using System.Diagnostics;
using Azure.Messaging.ServiceBus;
using Events.AzureServiceBus.Tests.Broker;
using Events.AzureServiceBus.Tests.Handlers;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Tests;
using AmqpError = Amqp.Framing.Error;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     An application that receives events, wired by its joints alone: what each outcome does with the message, and what the application does
///     when it stops. <see cref="ServiceBusEmulatorTests" /> has what only a broker of its own can prove.
/// </summary>
[NeedsDocker]
[ClassDataSource<PostgreSql>(Shared = SharedType.PerTestSession)]
[NotInParallel]
public class ReceivingTests(PostgreSql postgreSql)
{
    private const string TraceParent = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Hand_An_Event_To_Its_Handler_In_One_Scope_And_Complete_The_Message()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        var handling = host.Services.GetRequiredService<Handling>();
        var holds = host.Services.GetRequiredService<Holds>();

        await Send(broker, Message("first"));
        var handled = await handling.Next();
        var settled = await broker.Settlement();

        await settled.Should().BeEqualTo(new Settled("RocketLaunched/Subscriptions/launch-control", "first", "completed", null, null, 1));
        await handled.Event.Should().BeEqualTo(new RocketLaunched(Guid.Empty, "39A", LaunchWindow.Primary));
        await handled.Message.Id.Should().BeEqualTo("first");
        await handled.Message.Source.Should().BeEqualTo("/Mission.Control");
        await handled.Message.Time.Should().BeEqualTo(new DateTimeOffset(2026, 12, 28, 9, 30, 0, TimeSpan.Zero));
        await handled.Message.DeliveryCount.Should().BeEqualTo(1);
        await handled.Message.Subscription.Should().BeEqualTo("launch-control");

        await Send(broker, Message("second"));
        await broker.Settlement();
        await ReferenceEquals(holds.Handlers.First(), holds.Handlers.Last()).Should().BeFalse();
        await host.StopAsync(Cancellation);
    }

    // Neither Service Bus nor the application's own clients get what a handler publishes before its changes are committed, or when they never are.
    [Test]
    public async Task Should_Send_What_A_Handler_Publishes_Once_It_Commits_In_The_Trace_Of_Its_Event()
    {
        using var spans = new Spans();
        using var broker = new FakeServiceBus();
        var (saved, commit) = (new TaskCompletionSource(), new TaskCompletionSource());
        var pusher = new HeldPusher { MayPush = () => commit.Task.IsCompleted };
        using var host = await Start(broker, options => options.RetryDelay = TimeSpan.Zero, services => services.AddSingleton<IEventPusher<CountdownHeld>>(pusher));
        var attempts = 0;
        host.Services.GetRequiredService<Holds>().BeforeCommit = () =>
        {
            if (++attempts == 1) throw new InvalidOperationException("The database is away.");
            saved.SetResult();
            return commit.Task;
        };
        var message = Message("launched", """{"rocketId":"00000000-0000-0000-0000-000000000000","pad":"39A","window":"backup"}""");
        message.ApplicationProperties["cloudEvents_traceparent"] = TraceParent;

        await Send(broker, message);
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("abandoned");
        await saved.Task.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        // What is committed after that is sent, so the outbox was read.
        await using (var scope = host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync<MissionOutcome>(new Landed("40"), cancellationToken: Cancellation);
            await scope.ServiceProvider.GetRequiredService<LaunchContext>().SaveChangesAsync(Cancellation);
        }

        await Wait.Until(() => broker.Messages.Any(sent => sent.Body.Contains("\"40\"", StringComparison.Ordinal)), Cancellation);
        await broker.Messages.Any(sent => sent.Topic == "countdown.held").Should().BeFalse();

        commit.SetResult();
        var settled = new[] { await broker.Settlement(), await broker.Settlement() };
        await host.StopAsync(Cancellation);

        // The event itself, and the one its handler published, which the application receives too.
        await settled.Select(one => $"{one.Subscription} {one.Outcome}").Should().BeEquivalentTo(["RocketLaunched/Subscriptions/launch-control completed", "countdown.held/Subscriptions/launch-control completed"]);
        var held = broker.Messages.Single(sent => sent.Topic == "countdown.held");
        await pusher.PushedEarly.Should().BeEqualTo(0);
        var pushed = pusher.Pushed.Single();
        await pushed.Id.Should().BeEqualTo((string)held.Properties["cloudEvents_id"]);
        await pushed.TraceParent.Should().BeEqualTo((string)held.Properties["traceparent"]);
        // The first attempt published too, and was rolled back.
        var publish = spans.All.Single(span => span.OperationName == "publish CountdownHeld" && span.Id == pushed.TraceParent);
        var process = spans.All.Single(span => span.OperationName == "process RocketLaunched" && span.GetTagItem("messaging.servicebus.message.delivery_count") is 2);
        await publish.TraceId.ToString().Should().BeEqualTo("0af7651916cd43dd8448eb211c80319c");
        await publish.ParentSpanId.Should().BeEqualTo(process.SpanId);
    }

    [Test]
    public async Task Should_Deliver_An_Event_Again_After_The_Delay_Its_Handler_Asks_For()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => options.RetryDelay = TimeSpan.FromMinutes(1));
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => Task.FromResult<Outcome>(handled.Message.DeliveryCount == 1 ? new Retry(TimeSpan.FromMilliseconds(500)) { Reason = "The pad is wet." } : new Done());
        var clock = Stopwatch.StartNew();

        await Send(broker, Message("again"));

        await ( await broker.Settlement() ).Should().BeEqualTo(new Settled("RocketLaunched/Subscriptions/launch-control", "again", "abandoned", "The pad is wet.", null, 1));
        await clock.Elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(450));
        await ( await broker.Settlement() ).Should().BeEqualTo(new Settled("RocketLaunched/Subscriptions/launch-control", "again", "completed", null, null, 2));
        // The same event, whichever delivery it is.
        await handling.All.Select(handled => handled.Message.Id).Should().BeEquivalentTo(["again", "again"]);
        await host.StopAsync(Cancellation);
    }

    // The broker allows ten deliveries by default, and a namespace that is told nothing hands them out within a second.
    [Test]
    public async Task Should_Wait_Longer_After_Each_Failure()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => options.RetryDelay = TimeSpan.FromMilliseconds(150));
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => handled.Message.DeliveryCount < 4 ? throw new InvalidOperationException("The database is away.") : Task.FromResult<Outcome>(new Done());
        var clock = Stopwatch.StartNew();

        await Send(broker, Message("outage"));
        var first = await broker.Settlement();
        for (var i = 0; i < 2; i++) await broker.Settlement();
        var last = await broker.Settlement();

        await first.Reason.Should().BeEqualTo("System.InvalidOperationException");
        await last.Outcome.Should().BeEqualTo("completed");
        await last.DeliveryCount.Should().BeEqualTo(4);
        // 150, 300 and 600 milliseconds.
        await clock.Elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(1000));
        await host.StopAsync(Cancellation);
    }

    [Test]
    [Arguments(1, null, 2)]
    [Arguments(2, null, 4)]
    [Arguments(8, null, 256)]
    [Arguments(9, null, 300)]
    [Arguments(int.MaxValue, null, 300)]
    [Arguments(5, 7, 7)]
    [Arguments(1, 0, 0)]
    [Arguments(1, -1, 0)]
    [Arguments(1, 100000, 300)]
    public async Task Should_Have_A_Longest_Delay(int deliveryCount, int? requested, int expected) =>
        await new AzureServiceBusOptions().DelayAfter(deliveryCount, requested is { } seconds ? TimeSpan.FromSeconds(seconds) : null).Should().BeEqualTo(TimeSpan.FromSeconds(expected));

    [Test]
    public async Task Should_Move_A_Rejected_Event_To_The_Dead_Letter_Queue()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);
        // Longer than a reason may be.
        host.Services.GetRequiredService<Handling>().Answer = (_, _) => Task.FromResult<Outcome>(new Reject("No such pad") { Description = new('x', 5000) });

        await Send(broker, Message("rejected"));

        await ( await broker.Settlement() ).Should().BeEqualTo(new Settled("RocketLaunched/Subscriptions/launch-control", "rejected", "dead-lettered", "No such pad", new('x', 4096), 1));
        await host.StopAsync(Cancellation);
    }

    // None of these can be handled at any later delivery, and no handler sees them.
    [Test]
    [Arguments("Invalid", "Pad: ", """{"rocketId":"00000000-0000-0000-0000-000000000000","pad":"","window":"primary"}""", "RocketLaunched")]
    [Arguments("Unreadable", "JsonException", "<launched/>", "RocketLaunched")]
    [Arguments("Unreadable", "The body of the message is null.", "null", "RocketLaunched")]
    [Arguments("Unreadable", "JsonException", "", "RocketLaunched")]
    [Arguments("UnknownEvent", "The message carries RocketScrubbed, and not RocketLaunched.", "{}", "RocketScrubbed")]
    [Arguments("UnknownEvent", "The message doesn't say that it carries RocketLaunched.", "{}", null)]
    public async Task Should_Reject_What_No_Handler_Could_Handle(string reason, string description, string body, string? type)
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);

        await Send(broker, Message("broken", body, type));

        var settled = await broker.Settlement();
        await settled.Outcome.Should().BeEqualTo("dead-lettered");
        await settled.Reason.Should().BeEqualTo(reason);
        await settled.Description!.Should().Contain(description);
        await host.Services.GetRequiredService<Handling>().All.Should().BeEmpty();
        await host.StopAsync(Cancellation);
    }

    // CountdownHeld has no validator, and its handler is in a library.
    [Test]
    public async Task Should_Handle_An_Event_Without_Rules_In_A_Library()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker);

        await Send(broker, Message("held", """{"reason":""}""", "countdown.held"), "countdown.held");

        await ( await broker.Settlement() ).Should().BeEqualTo(new Settled("countdown.held/Subscriptions/launch-control", "held", "completed", null, null, 1));
        await host.Services.GetRequiredService<Handling>().All.Single().Event.Should().BeEqualTo(new CountdownHeld(""));
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Wait_For_The_Handlers_That_Run_When_It_Stops()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => options.MaxConcurrentEvents = 1);
        var handling = host.Services.GetRequiredService<Handling>();
        var finish = new TaskCompletionSource();
        var running = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        handling.Answer = async (_, cancellationToken) =>
        {
            running.SetResult(cancellationToken);
            await finish.Task;
            return new Done();
        };
        await Send(broker, Message("running"));
        var token = await running.Task.WaitAsync(Wait.Limit, Cancellation);

        var stop = host.StopAsync(Cancellation);
        // The host says so once the receiver was told to take no more, and right before it is asked to stop.
        await Wait.Until(() => host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested, Cancellation);
        await Send(broker, Message("late"));
        await stop.IsCompleted.Should().BeFalse();
        await token.IsCancellationRequested.Should().BeFalse();
        finish.SetResult();
        await stop;

        // Settled before the application was gone, and nothing else was taken.
        await broker.AllSettled.Select(settled => $"{settled.MessageId} {settled.Outcome}").Should().BeEquivalentTo(["running completed"]);
        await handling.All.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Give_Back_What_Waits_For_Its_Next_Delivery_When_It_Stops()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => (options.MaxConcurrentEvents, options.RetryDelay) = (1, TimeSpan.FromMinutes(5)));
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => Task.FromResult<Outcome>(handled.Message.Id == "waiting" ? new Retry() : new Done());
        await Send(broker, Message("waiting"));
        await handling.Next();
        // There is a place for one that comes later only once this one waits.
        await Send(broker, Message("next"));
        await ( await broker.Settlement() ).MessageId.Should().BeEqualTo("next");

        await host.StopAsync(Cancellation);

        // Once: it must not come back to the application that is stopping, which would use up its deliveries.
        await broker.AllSettled.Select(settled => $"{settled.Outcome} {settled.DeliveryCount}").Should().BeEquivalentTo(["completed 1", "abandoned 1"], CollectionOrdering.Matching);
    }

    // However long the broker takes to say that it has the event back, within what the receiver gives it.
    [Test]
    [Arguments(0)]
    [Arguments(500)]
    public async Task Should_Cancel_The_Handlers_The_Host_Can_No_Longer_Wait_For(int milliseconds)
    {
        using var broker = new FakeServiceBus();
        broker.RefuseSettlement = _ =>
        {
            Thread.Sleep(milliseconds);
            return null;
        };
        using var host = await Start(broker);
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new Done();
        };
        await Send(broker, Message("endless"));
        await handling.Next();

        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));
        try
        {
            await host.StopAsync(deadline.Token);
        }
        catch (OperationCanceledException) { }

        await broker.AllSettled.Select(settled => settled.Outcome).Should().BeEquivalentTo(["abandoned"]);
    }

    [Test]
    public async Task Should_Cancel_A_Handler_That_Takes_Too_Long()
    {
        using var broker = new FakeServiceBus();
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        using var host = await Start(broker, options => (options.MaxHandlingTime, options.RetryDelay) = (TimeSpan.FromMinutes(1), TimeSpan.Zero), services => services.AddSingleton<TimeProvider>(time));
        host.Services.GetRequiredService<Handling>().Answer = async (handled, cancellationToken) =>
        {
            if (handled.Message.DeliveryCount == 1) await Task.Delay(Timeout.Infinite, cancellationToken);
            return new Done();
        };

        await Send(broker, Message("slow"));
        // The clock stands still again for the second delivery, so that one has all the time it takes.
        await Wait.Until(() => !broker.AllSettled.IsEmpty, time, Cancellation);

        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("abandoned");
        await ( await broker.Settlement() ).Outcome.Should().BeEqualTo("completed");
        await host.StopAsync(Cancellation);
    }

    // What becomes of the message is the broker's to say then; the subscription goes on.
    [Test]
    public async Task Should_Go_On_When_A_Message_Can_No_Longer_Be_Settled()
    {
        using var broker = new FakeServiceBus();
        broker.RefuseSettlement = id => id.StartsWith("expired", StringComparison.Ordinal) ? new AmqpError("com.microsoft:message-lock-lost") { Description = "The lock supplied is invalid." } : null;
        using var host = await Start(broker, options => (options.MaxConcurrentEvents, options.RetryDelay) = (1, TimeSpan.Zero));
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => Task.FromResult<Outcome>(
            handled.Message.Id switch { "expired-retry" => new Retry(), "expired-reject" => new Reject("No"), _ => new Done() }
        );

        await Send(broker, Message("expired-done"), Message("expired-retry"), Message("expired-reject"), Message("fine"));

        await ( await broker.Settlement() ).MessageId.Should().BeEqualTo("fine");
        await handling.All.Select(handled => handled.Message.Id).Should().BeEquivalentTo(["expired-done", "expired-retry", "expired-reject", "fine"]);
        await host.StopAsync(Cancellation);
    }

    [Test]
    public async Task Should_Leave_The_Events_To_Others_When_Receiving_Is_Off()
    {
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => options.Receive = false);

        await Send(broker, Message("left"));
        // Another instance gets it, for the first time.
        using var other = await Start(broker);
        await ( await broker.Settlement() ).DeliveryCount.Should().BeEqualTo(1);
        await other.Services.GetRequiredService<Handling>().All.Count.Should().BeEqualTo(1);
        await other.StopAsync(Cancellation);
        await host.StopAsync(Cancellation);

        await host.Services.GetRequiredService<Handling>().All.Should().BeEmpty();
    }

    // The trace of a message is what LaunchPad, another CloudEvents producer or the Azure SDK alone put on it.
    [Test]
    [Arguments("cloudEvents_traceparent", TraceParent, true)]
    [Arguments("cloudEvents:traceparent", TraceParent, true)]
    [Arguments("traceparent", TraceParent, true)]
    [Arguments("Diagnostic-Id", TraceParent, true)]
    [Arguments("traceparent", "nonsense", false)]
    [Arguments(null, null, false)]
    public async Task Should_Handle_Each_Delivery_In_The_Trace_Of_Its_Event(string? property, string? value, bool traced)
    {
        using var spans = new Spans();
        using var broker = new FakeServiceBus();
        using var host = await Start(broker, options => options.RetryDelay = TimeSpan.Zero);
        var handling = host.Services.GetRequiredService<Handling>();
        handling.Answer = (handled, _) => handled.Message.DeliveryCount == 1 ? throw new InvalidOperationException("Not yet.") : Task.FromResult<Outcome>(new Done());
        var message = Message(Guid.NewGuid().ToString());
        if (property is { }) message.ApplicationProperties[property] = value;

        // The client puts the trace it sends in on a message that has none.
        Activity.Current = null;
        await Send(broker, message);
        for (var i = 0; i < 2; i++) await broker.Settlement();
        await host.StopAsync(Cancellation);

        var processed = spans.All.Where(span => span.OperationName == "process RocketLaunched" && span.GetTagItem("messaging.message.id") is string id && id == message.MessageId).ToArray();
        await processed.Select(span => $"{span.GetTagItem("messaging.servicebus.message.delivery_count")} {span.GetTagItem("launchpad.event.outcome")} {span.Status}").Should().BeEquivalentTo(["1 retry Error", "2 done Unset"]);
        await processed.All(span => span is { Kind: ActivityKind.Consumer }).Should().BeTrue();
        await processed[0].GetTagItem("messaging.destination.name").Should().BeEqualTo("RocketLaunched");
        await processed[0].GetTagItem("messaging.destination.subscription.name").Should().BeEqualTo("launch-control");
        await processed[0].StatusDescription.Should().BeEqualTo("Not yet.");
        await processed.Count(span => span.TraceId.ToString() == "0af7651916cd43dd8448eb211c80319c").Should().BeEqualTo(traced ? 2 : 0);
        await ( processed[0].TraceId != default ).Should().BeTrue();
        await handling.All.Select(handled => handled.Activity!.TraceId).Should().BeEquivalentTo(processed.Select(span => span.TraceId));
    }

    private Task<IHost> Start(FakeServiceBus broker, Action<AzureServiceBusOptions>? configure = null, Action<IServiceCollection>? services = null) =>
        Application.Start(postgreSql, broker.ConnectionString, broker.AdministrationConnectionString, configure, services);

    /// <summary>Stands for the clients of an event host that pushes.</summary>
    private sealed class HeldPusher : IEventPusher<CountdownHeld>
    {
        private int _pushedEarly;

        public ConcurrentQueue<PublishedEvent<CountdownHeld>> Pushed { get; } = [];

        public required Func<bool> MayPush { get; init; }

        public int PushedEarly => _pushedEarly;

        public ValueTask PushAsync(PublishedEvent<CountdownHeld> published, CancellationToken cancellationToken)
        {
            if (!MayPush()) Interlocked.Increment(ref _pushedEarly);
            Pushed.Enqueue(published);
            return ValueTask.CompletedTask;
        }
    }

    private static ServiceBusMessage Message(string id, string body = """{"rocketId":"00000000-0000-0000-0000-000000000000","pad":"39A","window":"primary"}""", string? type = "RocketLaunched")
    {
        var message = new ServiceBusMessage(body) { MessageId = id };
        message.ApplicationProperties["cloudEvents_id"] = id;
        message.ApplicationProperties["cloudEvents_source"] = "/Mission.Control";
        message.ApplicationProperties["cloudEvents_time"] = new DateTime(2026, 12, 28, 9, 30, 0, DateTimeKind.Utc);
        if (type is { }) message.ApplicationProperties["cloudEvents_type"] = type;
        return message;
    }

    // As another service does, without LaunchPad.
    private static async Task Send(FakeServiceBus broker, params ServiceBusMessage[] messages) => await Send(broker, messages, "RocketLaunched");

    private static async Task Send(FakeServiceBus broker, ServiceBusMessage message, string topic) => await Send(broker, [message], topic);

    private static async Task Send(FakeServiceBus broker, ServiceBusMessage[] messages, string topic)
    {
        await using var client = new ServiceBusClient(broker.ConnectionString);
        await using var sender = client.CreateSender(topic);
        foreach (var message in messages) await sender.SendMessageAsync(message, Cancellation);
    }
}
