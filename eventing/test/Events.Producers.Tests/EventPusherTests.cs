using System.Diagnostics;
using System.Transactions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

/// <summary>
///     Pushing an event gives it to the clients of every event host that lists it, at once and with one ID and time. It knows neither an outbox
///     nor a transaction.
/// </summary>
public partial class EventPusherTests
{
    private static readonly DateTimeOffset _now = new(2026, 7, 20, 20, 17, 40, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Push_An_Event_Over_Every_Host_With_One_Id_And_Time()
    {
        var (first, second) = (new Transport(), new Transport());
        await using var services = Services(first, second);

        await Push(services, new Launched("39A"));
        await Push(services, new Launched("40"));

        await first.Pushed.Select(p => p.Event.Pad).Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await second.Pushed.Should().BeEquivalentTo(first.Pushed, CollectionOrdering.Matching);
        await first.Pushed.Select(p => p.Time).Distinct().Should().BeEquivalentTo([_now]);
        await first.Pushed[0].Id.Should().NotBeEqualTo(first.Pushed[1].Id);
    }

    [Test]
    public async Task Should_Push_At_Once_In_An_Open_Transaction()
    {
        var (transport, outbox) = (new Transport(), new Outbox());
        await using var services = Services([transport], collection => collection.AddSingleton<IEventOutbox>(outbox));

        using (new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))
        {
            await Push(services, new Launched("39A"));
            await transport.Pushed.Count.Should().BeEqualTo(1);
        }

        await outbox.Added.Should().BeEqualTo(0);
    }

    // A backplane that is slow must not hold up the clients of another event host.
    [Test]
    public async Task Should_Not_Wait_For_A_Slow_Host_To_Push_Over_The_Others()
    {
        var (slow, second) = (new TaskCompletionSource(), new Transport());
        await using var services = Services(new Transport { Until = slow.Task }, second);

        var push = Push(services, new Launched("39A"));

        await second.Pushed.Count.Should().BeEqualTo(1);
        await push.IsCompleted.Should().BeFalse();
        slow.SetResult();
        await push;
    }

    // An application that publishes and pushes an event has both in one trace, where the names tell them apart.
    [Test]
    public async Task Should_Be_A_Span_Of_Its_Own_Name()
    {
        using var spans = new Spans();
        using var request = new Activity("request") { ActivityTraceFlags = ActivityTraceFlags.Recorded }.SetIdFormat(ActivityIdFormat.W3C).Start();
        var transport = new Transport();
        await using var services = Services(transport);

        await Push(services, new Launched("39A"));

        var push = spans.Of(request.TraceId).Single();
        await push.DisplayName.Should().BeEqualTo("push Launched");
        await push.GetTagItem("messaging.operation.name").Should().BeEqualTo("push");
        await push.ParentSpanId.Should().BeEqualTo(request.SpanId);
        await transport.Pushed.Single().TraceParent.Should().BeEqualTo(push.Id);
    }

    // The type argument decides, not the value's own type.
    [Test]
    public async Task Should_Push_As_The_Static_Type()
    {
        var (transport, logs) = (new Transport(), new TestLogs());
        await using var services = Services([transport], collection => collection.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Debug).AddProvider(logs)));

        await Push<Happened>(services, new Launched("39A"));

        await transport.Pushed.Should().BeEmpty();
        await logs.Of(LogLevel.Debug).Single().Should().Contain($"{typeof(Happened)} was pushed");
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Push_Over_The_Other_Hosts_When_One_Fails(bool atOnce)
    {
        var (failure, second) = (new InvalidOperationException("no JSON metadata"), new Transport());
        await using var services = Services(new Transport(failure) { Until = atOnce ? null : Task.Delay(1, Cancellation) }, second);

        var thrown = await Assert.That(async () => await Push(services, new Launched("39A"))).Throws<InvalidOperationException>();

        await thrown.Should().BeSameReferenceAs(failure);
        await second.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Throw_Every_Failure_When_Several_Hosts_Fail()
    {
        await using var services = Services(new Transport(new InvalidOperationException("first")), new Transport(new InvalidOperationException("second")));

        var thrown = await Assert.That(async () => await Push(services, new Launched("39A"))).Throws<AggregateException>();

        await thrown!.InnerExceptions.Select(e => e.Message).Should().BeEquivalentTo(["first", "second"]);
    }

    [Test]
    public async Task Should_Push_Nothing_When_Cancelled()
    {
        var transport = new Transport();
        await using var services = Services(transport);

        await Assert.That(async () => await Push(services, new Launched("39A"), new(true))).Throws<OperationCanceledException>();

        await transport.Pushed.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Refuse_Null()
    {
        await using var services = Services();

        await Assert.That(async () => await Push<Launched>(services, null!)).Throws<ArgumentNullException>();
    }

    private static ServiceProvider Services(params Transport[] transports) => Services(transports, null);

    private static ServiceProvider Services(Transport[] transports, Action<IServiceCollection>? configure)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        services.AddLaunchPadEvents().AddLaunchPadEvents();
        foreach (var transport in transports) services.AddSingleton<IEventPushTransport>(transport);
        configure?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    // Without a scope, as a background service has it.
    private static Task Push<TEvent>(IServiceProvider services, TEvent @event, CancellationToken? cancellationToken = null)
        where TEvent : IEvent => services.GetRequiredService<IEventPusher>().PushAsync(@event, cancellationToken ?? Cancellation).AsTask();

    [Event]
    private partial record Happened;

    [Event]
    private sealed partial record Launched(string Pad) : Happened;

    private sealed class Transport(Exception? failure = null) : IEventPushTransport
    {
        public List<PublishedEvent<Launched>> Pushed { get; } = [];

        public Task? Until { get; init; }

        public bool CanPush<TEvent>()
            where TEvent : IEvent => typeof(TEvent) == typeof(Launched);

        public ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
            where TEvent : IEvent
        {
            if (Until is { }) return new(Later());
            if (failure is { }) throw failure;
            Pushed.Add((PublishedEvent<Launched>)(object)published);
            return ValueTask.CompletedTask;

            async Task Later()
            {
                await Until;
                if (failure is { }) throw failure;
                Pushed.Add((PublishedEvent<Launched>)(object)published);
            }
        }
    }

    private sealed class Outbox : IEventOutbox
    {
        public int Added { get; private set; }

        public bool CanSend<TEvent>()
            where TEvent : IEvent => true;

        public ValueTask AddAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
            where TEvent : IEvent
        {
            Added++;
            return ValueTask.CompletedTask;
        }
    }
}
