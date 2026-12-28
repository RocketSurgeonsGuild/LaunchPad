using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;

namespace Extensions.Tests;

/// <summary>
///     Publishing an event gives it to every event host that lists it, once, with one ID and time.
/// </summary>
public class EventPublisherTests
{
    private static readonly DateTimeOffset _now = new(2026, 7, 20, 20, 17, 40, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Give_An_Event_To_Every_Host_With_One_Id_And_Time()
    {
        var (first, second) = (new Pusher(), new Pusher());
        await using var services = Services(first, second);

        await Publish(services, new Launched("39A"));
        await Publish(services, new Launched("40"));

        await first.Pushed.Select(p => p.Event.Pad).Should().BeEquivalentTo(["39A", "40"], CollectionOrdering.Matching);
        await second.Pushed.Should().BeEquivalentTo(first.Pushed, CollectionOrdering.Matching);
        await first.Pushed.Select(p => p.Time).Distinct().Should().BeEquivalentTo([_now]);
        await first.Pushed[0].Id.Should().NotBeEqualTo(first.Pushed[1].Id);
        // The version and the time a version 7 UUID starts with: a receiver can sort by the ID.
        await Guid.Parse(first.Pushed[0].Id).Version.Should().BeEqualTo(7);
        await first.Pushed[0].Id[..13].Should().BeEqualTo(Guid.CreateVersion7(_now).ToString()[..13]);
    }

    [Test]
    public async Task Should_Do_Nothing_With_An_Event_No_Host_Lists()
    {
        await using var services = Services();

        await Assert.That(async () => await Publish(services, new Launched("39A"))).ThrowsNothing();
    }

    // The type argument decides, not the value's own type.
    [Test]
    public async Task Should_Publish_As_The_Static_Type()
    {
        var pusher = new Pusher();
        await using var services = Services(pusher);

        await Publish<object>(services, new Launched("39A"));

        await pusher.Pushed.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Give_An_Event_To_The_Other_Hosts_When_One_Fails()
    {
        var (failure, second) = (new InvalidOperationException("no JSON metadata"), new Pusher());
        await using var services = Services(new Pusher(failure), second);

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<InvalidOperationException>();

        await thrown.Should().BeSameReferenceAs(failure);
        await second.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Throw_Every_Failure_When_Several_Hosts_Fail()
    {
        await using var services = Services(new Pusher(new InvalidOperationException("first")), new Pusher(new InvalidOperationException("second")));

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<AggregateException>();

        await thrown!.InnerExceptions.Select(e => e.Message).Should().BeEquivalentTo(["first", "second"]);
    }

    [Test]
    public async Task Should_Stop_When_Cancelled()
    {
        using var cancelled = new CancellationTokenSource();
        var (first, second) = (new Pusher { OnPush = cancelled.Cancel }, new Pusher());
        await using var services = Services(first, second);

        await Assert.That(async () => await Publish(services, new Launched("39A"), cancelled.Token)).Throws<OperationCanceledException>();
        await Assert.That(async () => await Publish(services, new Launched("40"), cancelled.Token)).Throws<OperationCanceledException>();

        await first.Pushed.Select(p => p.Event.Pad).Should().BeEquivalentTo(["39A"]);
        await second.Pushed.Should().BeEmpty();
    }

    // What an outbox keeps can still be rolled back, and what a client got can't be taken back.
    [Test]
    public async Task Should_Give_An_Event_To_The_Outboxes_First()
    {
        var outbox = new Outbox();
        var kept = -1;
        var pusher = new Pusher { OnPush = () => kept = outbox.Added.Count };
        await using var services = Services([outbox], [pusher]);

        await Publish(services, new Launched("39A"));

        await kept.Should().BeEqualTo(1);
        await outbox.Added.Should().BeEquivalentTo(pusher.Pushed);
    }

    [Test]
    public async Task Should_Throw_When_An_Outbox_Can_Not_Keep_An_Event()
    {
        var (failure, pusher) = (new InvalidOperationException("no JSON metadata"), new Pusher());
        await using var services = Services([new Outbox(failure)], [pusher]);

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<InvalidOperationException>();

        await thrown.Should().BeSameReferenceAs(failure);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Refuse_Null()
    {
        await using var services = Services();

        await Assert.That(async () => await Publish<Launched>(services, null!)).Throws<ArgumentNullException>();
    }

    private static ServiceProvider Services(params Pusher[] pushers) => Services([], pushers);

    private static ServiceProvider Services(Outbox[] outboxes, Pusher[] pushers)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        // As each event host does: adding the publisher again changes nothing, and the application's own clock stays.
        services.AddLaunchPadEvents().AddLaunchPadEvents();
        foreach (var outbox in outboxes) services.AddSingleton<IEventOutbox<Launched>>(outbox);
        foreach (var pusher in pushers) services.AddSingleton<IEventPusher<Launched>>(pusher);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task Publish<TEvent>(IServiceProvider services, TEvent @event, CancellationToken? cancellationToken = null)
        where TEvent : notnull
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken ?? Cancellation);
    }

    private sealed record Launched(string Pad);

    private sealed class Outbox(Exception? failure = null) : IEventOutbox<Launched>
    {
        public List<PublishedEvent<Launched>> Added { get; } = [];

        public ValueTask AddAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            if (failure is { }) throw failure;
            Added.Add(published);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Pusher(Exception? failure = null) : IEventPusher<Launched>
    {
        public List<PublishedEvent<Launched>> Pushed { get; } = [];

        public Action? OnPush { get; init; }

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            OnPush?.Invoke();
            if (failure is { }) throw failure;
            Pushed.Add(published);
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.CompletedTask;
        }
    }
}
