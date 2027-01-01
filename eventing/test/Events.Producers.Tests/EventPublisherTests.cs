using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

/// <summary>
///     Publishing an event gives it to the outbox of every event host that lists it, once, with one ID and time. Clients hear nothing of it:
///     <see cref="EventPusherTests" />.
/// </summary>
public partial class EventPublisherTests
{
    private static readonly DateTimeOffset _now = new(2026, 7, 20, 20, 17, 40, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Give_An_Event_To_Every_Outbox_With_One_Id_And_Time()
    {
        var (first, second) = (new Outbox(), new Outbox());
        await using var services = Services(first, second);

        await Publish(services, new Launched("39A"));
        await Publish(services, new Launched("40"));

        await first.Added.Select(p => p.Event.Pad).Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await second.Added.Should().BeEquivalentTo(first.Added, CollectionOrdering.Matching);
        await first.Added.Select(p => p.Time).Distinct().Should().BeEquivalentTo([_now]);
        await first.Added[0].Id.Should().NotBeEqualTo(first.Added[1].Id);
        // The version and the time a version 7 UUID starts with: a receiver can sort by the ID.
        await Guid.Parse(first.Added[0].Id).Version.Should().BeEqualTo(7);
        await first.Added[0].Id[..13].Should().BeEqualTo(Guid.CreateVersion7(_now).ToString()[..13]);
    }

    // A store can only do something with the options if it gets the application's own object.
    [Test]
    public async Task Should_Give_The_Options_To_Every_Outbox()
    {
        var (first, second, options) = (new Outbox(), new Outbox(), new EventPublishOptions());
        await using var services = Services(first, second);
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), options, Cancellation);

        await first.Added.Single().Options.Should().BeSameReferenceAs(options);
        await second.Added.Single().Options.Should().BeSameReferenceAs(options);
    }

    // Each of these is how applications call it, so each has to compile.
    [Test]
    public async Task Should_Publish_Without_Options()
    {
        var outbox = new Outbox();
        await using var services = Services(outbox);
        await using var scope = services.CreateAsyncScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        await publisher.PublishAsync(new Launched("1"));
        await publisher.PublishAsync(new Launched("2"), cancellationToken: Cancellation);
        await publisher.PublishAsync(new Launched("3"), null, Cancellation);

        await outbox.Added.Select(p => p.Event.Pad).Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
        await outbox.Added.Any(p => p.Options is { }).Should().BeFalse();
    }

    // Only the log says so, as an event that only clients get is pushed.
    [Test]
    public async Task Should_Say_That_No_Broker_Gets_An_Event()
    {
        var (logs, transport) = (new TestLogs(), new Transport());
        await using var services = Services([], collection => collection.AddSingleton<IEventPushTransport>(transport).AddLogging(logging => logging.SetMinimumLevel(LogLevel.Debug).AddProvider(logs)));

        await Publish(services, new Launched("39A"));

        await transport.Pushed.Should().BeEqualTo(0);
        await logs.Of(LogLevel.Debug).Single().Should().Contain($"{typeof(Launched)}").And.Contain(nameof(IEventPusher));
    }

    // The type argument decides, not the value's own type.
    [Test]
    public async Task Should_Publish_As_The_Static_Type()
    {
        var outbox = new Outbox();
        await using var services = Services(outbox);

        await Publish<Happened>(services, new Launched("39A"));

        await outbox.Added.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Give_An_Event_To_The_Other_Outboxes_When_One_Fails()
    {
        var (failure, second) = (new InvalidOperationException("no JSON metadata"), new Outbox());
        await using var services = Services(new Outbox(failure), second);

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<InvalidOperationException>();

        await thrown.Should().BeSameReferenceAs(failure);
        await second.Added.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Throw_Every_Failure_When_Several_Outboxes_Fail()
    {
        await using var services = Services(new Outbox(new InvalidOperationException("first")), new Outbox(new InvalidOperationException("second")));

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<AggregateException>();

        await thrown!.InnerExceptions.Select(e => e.Message).Should().BeEquivalentTo(["first", "second"]);
    }

    [Test]
    public async Task Should_Stop_When_Cancelled()
    {
        using var cancelled = new CancellationTokenSource();
        var (first, second) = (new Outbox { OnAdd = cancelled.Cancel }, new Outbox());
        await using var services = Services(first, second);

        await Assert.That(async () => await Publish(services, new Launched("39A"), cancelled.Token)).Throws<OperationCanceledException>();
        await Assert.That(async () => await Publish(services, new Launched("40"), cancelled.Token)).Throws<OperationCanceledException>();

        await first.Added.Select(p => p.Event.Pad).Should().BeEquivalentTo(["39A"]);
        await second.Added.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Refuse_Null()
    {
        await using var services = Services();

        await Assert.That(async () => await Publish<Launched>(services, null!)).Throws<ArgumentNullException>();
    }

    private static ServiceProvider Services(params Outbox[] outboxes) => Services(outboxes, null);

    private static ServiceProvider Services(Outbox[] outboxes, Action<IServiceCollection>? configure)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        // As each event host does: adding the publisher again changes nothing, and the application's own clock stays.
        services.AddLaunchPadEvents().AddLaunchPadEvents();
        foreach (var outbox in outboxes) services.AddSingleton<IEventOutbox>(outbox);
        configure?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task Publish<TEvent>(IServiceProvider services, TEvent @event, CancellationToken? cancellationToken = null)
        where TEvent : IEvent
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken: cancellationToken ?? Cancellation);
    }

    [Event]
    private partial record Happened;

    [Event]
    private sealed partial record Launched(string Pad) : Happened;

    private sealed class Outbox(Exception? failure = null) : IEventOutbox
    {
        public List<PublishedEvent<Launched>> Added { get; } = [];

        public Action? OnAdd { get; init; }

        public bool CanSend<TEvent>()
            where TEvent : IEvent => typeof(TEvent) == typeof(Launched);

        public ValueTask AddAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
            where TEvent : IEvent
        {
            if (failure is { }) throw failure;
            Added.Add((PublishedEvent<Launched>)(object)published);
            OnAdd?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Transport : IEventPushTransport
    {
        public int Pushed { get; private set; }

        public bool CanPush<TEvent>()
            where TEvent : IEvent => true;

        public ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
            where TEvent : IEvent
        {
            Pushed++;
            return ValueTask.CompletedTask;
        }
    }
}
