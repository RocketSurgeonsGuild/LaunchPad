using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.Tests;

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
        await Pushes(services);
        await second.Pushed.Should().BeEquivalentTo(first.Pushed, CollectionOrdering.Matching);
        await first.Pushed.Select(p => p.Time).Distinct().Should().BeEquivalentTo([_now]);
        await first.Pushed[0].Id.Should().NotBeEqualTo(first.Pushed[1].Id);
        // The version and the time a version 7 UUID starts with: a receiver can sort by the ID.
        await Guid.Parse(first.Pushed[0].Id).Version.Should().BeEqualTo(7);
        await first.Pushed[0].Id[..13].Should().BeEqualTo(Guid.CreateVersion7(_now).ToString()[..13]);
    }

    // A store or a transport can only do something with the options if it gets the application's own object.
    [Test]
    public async Task Should_Give_The_Options_To_Every_Outbox_And_Host()
    {
        var (outbox, pusher, options) = (new Outbox { CommitsAtOnce = true }, new Pusher(), new EventPublishOptions());
        await using var services = Services([outbox], [pusher]);
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(new Launched("39A"), options, Cancellation);

        await Pushes(services);
        await outbox.Added.Single().Options.Should().BeSameReferenceAs(options);
        await pusher.Pushed.Single().Options.Should().BeSameReferenceAs(options);
    }

    // Each of these is how applications call it, so each has to compile.
    [Test]
    public async Task Should_Publish_Without_Options()
    {
        var (outbox, pusher) = (new Outbox { CommitsAtOnce = true }, new Pusher());
        await using var services = Services([outbox], [pusher]);
        await using var scope = services.CreateAsyncScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

        await publisher.PublishAsync(new Launched("1"));
        await publisher.PublishAsync(new Launched("2"), cancellationToken: Cancellation);
        await publisher.PublishAsync(new Launched("3"), null, Cancellation);

        await Pushes(services);
        await outbox.Added.Select(p => p.Event.Pad).Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
        await pusher.Pushed.Select(p => p.Event.Pad).Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
        await outbox.Added.Concat(pusher.Pushed).Any(p => p.Options is { }).Should().BeFalse();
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

        await Pushes(services);
        await pusher.Pushed.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Give_An_Event_To_The_Other_Hosts_When_One_Fails()
    {
        var (failure, second) = (new InvalidOperationException("no JSON metadata"), new Pusher());
        await using var services = Services(new Pusher(failure), second);

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<InvalidOperationException>();

        await thrown.Should().BeSameReferenceAs(failure);
        await Pushes(services);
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
        await Pushes(services);
        await second.Pushed.Should().BeEmpty();
    }

    // What an outbox keeps can still be rolled back, and what a client got can't be taken back.
    [Test]
    public async Task Should_Push_What_An_Outbox_Keeps_Once_It_Is_Committed()
    {
        var (outbox, pusher) = (new Outbox(), new Pusher());
        await using var services = Services([outbox], [pusher]);

        await Publish(services, new Launched("39A"));
        await outbox.Added.Count.Should().BeEqualTo(1);
        await Pushes(services);
        await pusher.Pushed.Should().BeEmpty();

        // A store that reports a commit twice pushes once.
        outbox.Commits.Single()!.Committed();
        outbox.Commits.Single()!.Committed();

        await Pushes(services);
        await pusher.Pushed.Should().BeEquivalentTo(outbox.Added);
        await outbox.Commits.Single()!.EventId.Should().BeEqualTo(outbox.Added.Single().Id);
        await outbox.Commits.Single()!.EventType.Should().BeEqualTo(typeof(Launched));
    }

    [Test]
    public async Task Should_Push_Once_Every_Outbox_Has_Committed()
    {
        var (first, second, pusher) = (new Outbox(), new Outbox(), new Pusher());
        await using var services = Services([first, second], [pusher]);

        await Publish(services, new Launched("39A"));
        first.Commits.Single()!.Committed();
        first.Commits.Single()!.Committed();
        await Pushes(services);
        await pusher.Pushed.Should().BeEmpty();
        second.Commits.Single()!.Committed();

        await Pushes(services);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    // A database without transactions, where adding is saving.
    [Test]
    public async Task Should_Push_When_An_Outbox_Commits_At_Once()
    {
        var pusher = new Pusher();
        await using var services = Services([new Outbox { CommitsAtOnce = true }], [pusher]);

        await Publish(services, new Launched("39A"));

        await Pushes(services);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Have_Nothing_To_Commit_When_No_Host_Pushes_An_Event()
    {
        var outbox = new Outbox();
        await using var services = Services([outbox], []);

        await Publish(services, new Launched("39A"));

        await outbox.Commits.Should().BeEquivalentTo([(EventCommit?)null]);
    }

    // The caller has its answer by then, and the token of its request can be cancelled.
    [Test]
    public async Task Should_Log_A_Push_That_Fails_After_The_Commit()
    {
        var (logs, failure) = (new TestLogs(), new InvalidOperationException("no JSON metadata"));
        using var request = new CancellationTokenSource();
        var (outbox, failing, second) = (new Outbox(), new Pusher(failure), new Pusher());
        await using var services = Services([outbox], [failing, second], collection => collection.AddLogging(logging => logging.AddProvider(logs)));

        await Publish(services, new Launched("39A"), request.Token);
        await request.CancelAsync();
        outbox.Commits.Single()!.Committed();

        await Pushes(services);
        await second.Pushed.Count.Should().BeEqualTo(1);
        await logs.Failures.Single().Should().BeSameReferenceAs(failure);
        await logs.Of(LogLevel.Error).Single().Should().Contain($"({outbox.Added.Single().Id}) was committed");
    }

    // Those behind it wait for it, and the clients of the other hosts don't.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Give_Up_On_A_Push_That_Takes_Too_Long_After_The_Commit(bool looksAtItsToken)
    {
        var (logs, time) = (new TestLogs(), new FakeTimeProvider(_now));
        var (outbox, hanging, second) = (new Outbox(), new Pusher { Hangs = looksAtItsToken ? token => Task.Delay(Timeout.Infinite, token) : _ => new TaskCompletionSource().Task }, new Pusher());
        await using var services = Services([outbox], [hanging, second], collection => collection.AddSingleton<TimeProvider>(time).AddLogging(logging => logging.AddProvider(logs)));
        await Publish(services, new Launched("39A"));

        outbox.Commits.Single()!.Committed();
        await SpinUntil(() => hanging.Started == 1);
        await Pushes(services, second);
        await second.Pushed.Count.Should().BeEqualTo(1);
        await logs.Of(LogLevel.Error).Should().BeEmpty();
        time.Advance(TimeSpan.FromSeconds(10));
        await Pushes(services);

        await second.Pushed.Count.Should().BeEqualTo(1);
        await ( logs.Failures.Single() is TimeoutException ).Should().BeTrue();
        await logs.Of(LogLevel.Error).Should().HaveSingleItem();
    }

    // Whoever published it waits, and is told which host it was. The other hosts have had it by then.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Give_Up_On_A_Push_That_Takes_Too_Long_Outside_A_Transaction(bool looksAtItsToken)
    {
        var time = new FakeTimeProvider(_now);
        var (hanging, second) = (new Pusher { Hangs = looksAtItsToken ? token => Task.Delay(Timeout.Infinite, token) : _ => new TaskCompletionSource().Task }, new Pusher());
        await using var services = Services([], [hanging, second], collection => collection.AddSingleton<TimeProvider>(time));

        var published = Publish(services, new Launched("39A"));
        await published.IsCompleted.Should().BeFalse();
        time.Advance(TimeSpan.FromSeconds(10));

        var thrown = await Assert.That(() => published.WaitAsync(TimeSpan.FromSeconds(10), Cancellation)).Throws<TimeoutException>();
        await thrown!.Message.Should().Contain($"{typeof(Pusher)}").And.Contain($"{typeof(Launched)}").And.Contain("10 seconds");
        await Pushes(services);
        await second.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Stop_Waiting_For_A_Push_When_The_Caller_Does(bool looksAtItsToken)
    {
        using var request = new CancellationTokenSource();
        var hanging = new Pusher { Hangs = looksAtItsToken ? token => Task.Delay(Timeout.Infinite, token) : _ => new TaskCompletionSource().Task };
        await using var services = Services([], [hanging]);

        var published = Publish(services, new Launched("39A"), request.Token);
        await request.CancelAsync();

        await Assert.That(() => published.WaitAsync(TimeSpan.FromSeconds(10), Cancellation)).Throws<OperationCanceledException>();
    }

    // Nobody waits for it any more, but it says what went wrong. One that only ends because it was given up says nothing new.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Log_A_Push_That_Fails_After_It_Was_Given_Up(bool afterACommit)
    {
        var (logs, time, failure, push) = (new TestLogs(), new FakeTimeProvider(_now), new InvalidOperationException("the backplane is gone"), new TaskCompletionSource());
        var outbox = new Outbox { CommitsAtOnce = true };
        Pusher[] pushers = [new() { Hangs = _ => push.Task }, new() { Hangs = token => Task.Delay(Timeout.Infinite, token) }];
        await using var services = Services(
            afterACommit ? [outbox] : [],
            pushers,
            collection => collection.AddSingleton<TimeProvider>(time).AddLogging(logging => logging.AddProvider(logs))
        );
        var published = Publish(services, new Launched("39A"));
        await SpinUntil(() => pushers.All(pusher => pusher.Started == 1));
        time.Advance(TimeSpan.FromSeconds(10));
        await published.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Pushes(services);
        var before = logs.Of(LogLevel.Error).Count();

        push.SetException(failure);

        await SpinUntil(() => logs.Of(LogLevel.Error).Count() > before);
        await logs.Failures.Last().Should().BeSameReferenceAs(failure);
        await logs.Of(LogLevel.Error).Last().Should().Contain($"{typeof(Pusher)}");
        await logs.Of(LogLevel.Error).Count().Should().BeEqualTo(before + 1);
    }

    // Nothing will say whether what the event is about was saved.
    [Test]
    public async Task Should_Throw_And_Not_Push_When_An_Outbox_Can_Not_Keep_An_Event()
    {
        var (failure, second, pusher) = (new InvalidOperationException("no JSON metadata"), new Outbox(), new Pusher());
        await using var services = Services([new Outbox(failure), second], [pusher]);

        var thrown = await Assert.That(async () => await Publish(services, new Launched("39A"))).Throws<InvalidOperationException>();
        second.Commits.Single()!.Committed();

        await thrown.Should().BeSameReferenceAs(failure);
        await Pushes(services);
        await pusher.Pushed.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Wait_For_A_Transaction_When_No_Outbox_Lists_An_Event()
    {
        var (open, none, pusher) = (new Transaction(true), new Transaction(false), new Pusher());
        await using var services = Services([], [pusher], collection => collection.AddSingleton<IEventTransaction>(open).AddSingleton<IEventTransaction>(none));

        await Publish(services, new Launched("39A"));
        await Pushes(services);
        await pusher.Pushed.Should().BeEmpty();
        open.Commits.Single().Committed();

        await Pushes(services);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    // The outbox may be saved in another transaction than the one that is open, or without one.
    [Test]
    public async Task Should_Leave_The_Commit_To_The_Outbox_That_Keeps_An_Event()
    {
        var (transaction, outbox, pusher) = (new Transaction(true), new Outbox(), new Pusher());
        await using var services = Services([outbox], [pusher], collection => collection.AddSingleton<IEventTransaction>(transaction));

        await Publish(services, new Launched("39A"));
        outbox.Commits.Single()!.Committed();

        await transaction.Commits.Should().BeEmpty();
        await Pushes(services);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Push_At_Once_When_No_Transaction_Is_Open()
    {
        var pusher = new Pusher();
        await using var services = Services([], [pusher], collection => collection.AddSingleton<IEventTransaction>(new Transaction(false)));

        await Publish(services, new Launched("39A"));

        await Pushes(services);
        await pusher.Pushed.Count.Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Refuse_Null()
    {
        await using var services = Services();

        await Assert.That(async () => await Publish<Launched>(services, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Waits until everything that was committed so far is pushed or given up, on every event host or on one.</summary>
    private static Task Pushes(IServiceProvider services, Pusher? host = null)
    {
        var queue = services.GetRequiredService<EventPushQueue>();
        return ( host is { } ? queue.PushedAsync(host) : queue.PushedAsync() ).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
    }

    private static async Task SpinUntil(Func<bool> condition)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        while (!condition()) await Task.Delay(1, limit.Token);
    }

    private static ServiceProvider Services(params Pusher[] pushers) => Services([], pushers);

    private static ServiceProvider Services(Outbox[] outboxes, Pusher[] pushers, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        // As each event host does: adding the publisher again changes nothing, and the application's own clock stays.
        services.AddLaunchPadEvents().AddLaunchPadEvents();
        foreach (var outbox in outboxes) services.AddSingleton<IEventOutbox<Launched>>(outbox);
        foreach (var pusher in pushers) services.AddSingleton<IEventPusher<Launched>>(pusher);
        configure?.Invoke(services);
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task Publish<TEvent>(IServiceProvider services, TEvent @event, CancellationToken? cancellationToken = null)
        where TEvent : notnull
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken: cancellationToken ?? Cancellation);
    }

    private sealed record Launched(string Pad);

    private sealed class Outbox(Exception? failure = null) : IEventOutbox<Launched>
    {
        public List<PublishedEvent<Launched>> Added { get; } = [];

        public List<EventCommit?> Commits { get; } = [];

        public bool CommitsAtOnce { get; init; }

        public ValueTask AddAsync(PublishedEvent<Launched> published, EventCommit? commit, CancellationToken cancellationToken)
        {
            if (failure is { }) throw failure;
            Added.Add(published);
            Commits.Add(commit);
            if (CommitsAtOnce) commit?.Committed();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class Transaction(bool isOpen) : IEventTransaction
    {
        public List<EventCommit> Commits { get; } = [];

        public bool TryJoin(EventCommit commit)
        {
            if (isOpen) Commits.Add(commit);
            return isOpen;
        }
    }

    private sealed class Pusher(Exception? failure = null) : IEventPusher<Launched>
    {
        private int _started;

        public List<PublishedEvent<Launched>> Pushed { get; } = [];

        public Action? OnPush { get; init; }

        public Func<CancellationToken, Task>? Hangs { get; init; }

        public int Started => _started;

        public async ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _started);
            OnPush?.Invoke();
            if (Hangs is { }) await Hangs(cancellationToken);
            if (failure is { }) throw failure;
            Pushed.Add(published);
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
