using System.Collections.Concurrent;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Tests;

#pragma warning disable CA2025 // Every task that uses a host is awaited before the host is disposed

namespace Events.Producers.Tests;

/// <summary>
///     The events of committed changes are pushed in the background: by each event host in their order, and only as many as fit in its queue.
/// </summary>
public class EventPushQueueTests
{
    private static readonly AsyncLocal<string?> _request = new();

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // Whatever their types are.
    [Test]
    public async Task Should_Push_The_Events_Of_A_Host_In_Order_And_Those_Of_Another_Meanwhile()
    {
        var backplane = new TaskCompletionSource();
        var (slow, other) = (new Clients { OnPush = (_, _) => backplane.Task }, new Clients());
        using var host = Build([slow, other]);
        var all = Enumerable.Range(0, 50).Select(i => $"{i}").ToArray();

        foreach (var pad in all) await Commit(host, pad, int.Parse(pad, System.Globalization.CultureInfo.InvariantCulture) % 2 == 0);
        await Queue(host).PushedAsync(other).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await other.Pushed.Should().BeEquivalentTo(all, CollectionOrdering.Matching);
        await slow.Pushed.Should().BeEmpty();
        await slow.Started.Should().BeLessThanOrEqualTo(1);

        backplane.SetResult();
        await Pushes(host);
        await slow.Pushed.Should().BeEquivalentTo(all, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Give_Up_On_An_Event_That_Finds_The_Queue_Full()
    {
        var (logs, backplane) = (new TestLogs(), new TaskCompletionSource());
        var (slow, other) = (new Clients { OnPush = (_, _) => backplane.Task }, new Clients());
        using var host = Build([slow, other], logs, services => services.Configure<EventPushOptions>(options => options.QueueSize = 2));

        await Commit(host, "pushing");
        await Wait.Until(() => slow.Started == 1, Cancellation);
        foreach (var pad in (string[])["1", "2", "lost"])
        {
            await Commit(host, pad);
            await Queue(host).PushedAsync(other).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        }

        await logs.Messages(LogLevel.Warning).Single().Should().Contain($"{typeof(Launched)}").And.Contain("was committed, but not pushed to the clients of").And.Contain("2 events");
        backplane.SetResult();
        await Pushes(host);
        // There is room again.
        await Commit(host, "3");
        await Pushes(host);

        await slow.Pushed.Should().BeEquivalentTo(["pushing", "1", "2", "3"], CollectionOrdering.Matching);
        await other.Pushed.Should().BeEquivalentTo(["pushing", "1", "2", "lost", "3"], CollectionOrdering.Matching);
        await logs.Messages(LogLevel.Warning).Count().Should().BeEqualTo(1);
    }

    // The next one has all of its time, however long the first took.
    [Test]
    public async Task Should_Give_Each_Push_Its_Own_Time()
    {
        var (logs, time) = (new TestLogs(), new FakeTimeProvider());
        var clients = new Clients { OnPush = (pad, token) => pad == "3" ? Task.CompletedTask : Task.Delay(Timeout.Infinite, token) };
        using var host = Build([clients], logs, services => services.AddSingleton<TimeProvider>(time));

        foreach (var pad in (string[])["1", "2", "3"]) await Commit(host, pad);
        for (var push = 1; push <= 2; push++)
        {
            await Wait.Until(() => clients.Started == push, Cancellation);
            time.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromTicks(1));
            await logs.Messages(LogLevel.Error).Count().Should().BeEqualTo(push - 1);
            time.Advance(TimeSpan.FromTicks(1));
        }

        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["3"]);
        await logs.Messages(LogLevel.Error).Count().Should().BeEqualTo(2);
    }

    // One publisher's events stay in order, whether or not it has a transaction for each.
    [Test]
    public async Task Should_Push_At_Once_After_What_Waits()
    {
        var backplane = new TaskCompletionSource();
        var clients = new Clients { OnPush = (_, _) => backplane.Task };
        using var host = Build([clients]);
        await Commit(host, "1");
        await Commit(host, "2");

        var published = Publish(host, new Counted("3"));
        await Wait.Until(() => clients.Started == 1, Cancellation);
        await published.IsCompleted.Should().BeFalse();
        backplane.SetResult();
        await published.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await clients.Pushed.Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Say_That_The_Events_Before_It_Took_Too_Long()
    {
        var time = new FakeTimeProvider();
        var clients = new Clients { OnPush = (_, token) => Task.Delay(TimeSpan.FromSeconds(6), time, token) };
        using var host = Build([clients], configure: services => services.AddSingleton<TimeProvider>(time));
        await Commit(host, "1");
        await Commit(host, "2");
        await Wait.Until(() => clients.Started == 1, Cancellation);

        var published = Publish(host, new Counted("3"));
        time.Advance(TimeSpan.FromSeconds(6));
        await Wait.Until(() => clients.Started == 2, Cancellation);
        time.Advance(TimeSpan.FromSeconds(4));

        await Assert.That(() => published.WaitAsync(TimeSpan.FromSeconds(30), Cancellation)).Throws<TimeoutException>().WithMessageContaining("had to push before");
        time.Advance(TimeSpan.FromSeconds(2));
        await Pushes(host);
        await clients.Pushed.Should().BeEquivalentTo(["1", "2"], CollectionOrdering.Matching);
    }

    // The log of an application can fail too.
    [Test]
    public async Task Should_Go_On_After_A_Push_Whose_Failure_Could_Not_Be_Logged()
    {
        var clients = new Clients { OnPush = (pad, _) => pad == "1" ? Task.FromException(new InvalidOperationException("The backplane is away.")) : Task.CompletedTask };
        using var host = Build([clients], configure: services => services.AddSingleton<ILoggerProvider, FailingLogs>());

        foreach (var pad in (string[])["1", "2", "3"]) await Commit(host, pad);
        await Pushes(host);

        await clients.Pushed.Should().BeEquivalentTo(["2", "3"], CollectionOrdering.Matching);
    }

    // The changes are saved by then, and the other event hosts get the event.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Not_Fail_A_Commit_For_A_Pusher_That_Can_Not_Say_Its_Event_Host(bool logFails)
    {
        var (logs, clients) = (new TestLogs(), new Clients());
        using var host = Build(
            [clients],
            logs,
            services =>
            {
                services.Insert(0, ServiceDescriptor.Singleton<IEventPusher<Launched>>(new Homeless()));
                if (logFails) services.AddSingleton<ILoggerProvider, FailingLogs>();
            }
        );

        await Commit(host, "39A");
        await Pushes(host);

        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await logs.Of(LogLevel.Error).Single().Should().Contain("could not push it to its clients");
    }

    // The push isn't part of the request that committed, and must not see its user or join its transaction.
    [Test]
    public async Task Should_Not_Push_In_The_Context_Of_The_Commit()
    {
        var seen = "nothing";
        var clients = new Clients
        {
            OnPush = (_, _) =>
            {
                seen = _request.Value;
                return Task.CompletedTask;
            },
        };
        using var host = Build([clients]);

        _request.Value = "launch control";
        await Commit(host, "39A");
        await Pushes(host);

        await clients.Pushed.Should().BeEquivalentTo(["39A"]);
        await seen.Should().BeNull();
    }

    [Test]
    public async Task Should_Push_What_Waits_When_The_Application_Stops()
    {
        var (logs, backplane) = (new TestLogs(), new TaskCompletionSource());
        var clients = new Clients { OnPush = (_, _) => backplane.Task };
        // Services stop in the reverse order of their registration: this one is the last, and commits something then.
        var last = new CommitsWhenItStops();
        using var host = Build([clients], logs, services => services.Insert(0, ServiceDescriptor.Singleton<IHostedService>(last)));
        last.Commit = () => Commit(host, "3");
        await host.StartAsync(Cancellation);
        await Commit(host, "1");
        await Commit(host, "2");

        var stopping = host.StopAsync(Cancellation);
        await Wait.Until(() => clients.Started == 1, Cancellation);
        backplane.SetResult();
        await stopping;

        await clients.Pushed.Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
        await logs.Messages(LogLevel.Warning).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Say_How_Many_Events_It_Gave_Up_When_The_Application_Stops()
    {
        var (logs, time) = (new TestLogs(), new FakeTimeProvider());
        var (hanging, other) = (new Clients { OnPush = (_, token) => Task.Delay(Timeout.Infinite, token) }, new Clients());
        using var host = Build([hanging, other], logs, services => services.AddSingleton<TimeProvider>(time));
        await host.StartAsync(Cancellation);
        foreach (var pad in (string[])["1", "2", "3"]) await Commit(host, pad);
        await Wait.Until(() => hanging.Started == 1, Cancellation);
        await Queue(host).PushedAsync(other).WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        var stopping = host.StopAsync(Cancellation);
        await stopping.IsCompleted.Should().BeFalse();
        // Less than the time of the push that is on its way.
        time.Advance(new EventPushOptions().StopTimeout);
        await stopping.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await logs.Messages(LogLevel.Warning).Single().Should().Contain("before 3 committed events");
        await other.Pushed.Should().BeEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
        await Commit(host, "4");
        await logs.Messages(LogLevel.Warning).Last().Should().Contain("as the application has stopped");
        await Pushes(host);
        await hanging.Started.Should().BeEqualTo(1);
        await logs.Messages(LogLevel.Error).Should().BeEmpty();
    }

    // A host that was never started, or whose time to stop was over.
    [Test]
    public async Task Should_Say_How_Many_Events_It_Gave_Up_When_The_Application_Ends()
    {
        var logs = new TestLogs();
        var clients = new Clients { OnPush = (_, token) => Task.Delay(Timeout.Infinite, token) };
        using (var host = Build([clients], logs))
        {
            await Commit(host, "1");
            await Commit(host, "2");
            await Wait.Until(() => clients.Started == 1, Cancellation);
        }

        await logs.Messages(LogLevel.Warning).Single().Should().Contain("before 2 committed events");
    }

    [Test]
    public async Task Should_Refuse_Options_That_Make_No_Sense()
    {
        await Assert.That(() => new EventPushOptions { QueueSize = 0 }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new EventPushOptions { StopTimeout = TimeSpan.FromSeconds(-1) }).Throws<ArgumentOutOfRangeException>();
    }

    private static EventPushQueue Queue(IHost host) => host.Services.GetRequiredService<EventPushQueue>();

    private static Task Pushes(IHost host) => Queue(host).PushedAsync().WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

    private static IHost Build(Clients[] all, TestLogs? logs = null, Action<IServiceCollection>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new());
        if (logs is { }) builder.Logging.AddProvider(logs);
        builder.Services.AddLaunchPadEvents();
        builder.Services.AddScoped<Changes>().AddScoped<IEventOutbox<Launched>, Outbox<Launched>>().AddScoped<IEventOutbox<Held>, Outbox<Held>>();
        foreach (var clients in all)
        {
            builder.Services.AddSingleton<IEventPusher<Launched>>(new Pusher<Launched>(clients, launched => launched.Pad))
                            .AddSingleton<IEventPusher<Held>>(new Pusher<Held>(clients, held => held.Pad))
                            .AddSingleton<IEventPusher<Counted>>(new Pusher<Counted>(clients, counted => counted.Pad));
        }

        // Nobody moves it, so no push is given up on because the machine was slow. A test of such a limit has a clock of its own.
        builder.Services.AddSingleton<TimeProvider>(new FakeTimeProvider());
        configure?.Invoke(builder.Services);
        return builder.Build();
    }

    private static Task Commit(IHost host, string pad, bool launched = true) => launched ? Publish(host, new Launched(pad)) : Publish(host, new Held(pad));

    /// <summary>Publishes an event and commits the changes it is part of, if there are any.</summary>
    private static async Task Publish<TEvent>(IHost host, TEvent @event)
        where TEvent : notnull
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken: Cancellation);
        scope.ServiceProvider.GetRequiredService<Changes>().Commit?.Committed();
    }

    private sealed record Launched(string Pad);

    private sealed record Held(string Pad);

    /// <summary>No outbox keeps it, so it is pushed at once.</summary>
    private sealed record Counted(string Pad);

    /// <summary>What a request is about to save.</summary>
    private sealed class Changes
    {
        public EventCommit? Commit { get; set; }
    }

    private sealed class Outbox<TEvent>(Changes changes) : IEventOutbox<TEvent>
        where TEvent : notnull
    {
        public ValueTask AddAsync(PublishedEvent<TEvent> published, EventCommit? commit, CancellationToken cancellationToken)
        {
            changes.Commit = commit;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The clients of an event host.</summary>
    private sealed class Clients
    {
        private int _started;

        public ConcurrentQueue<string> Pushed { get; } = [];

        public Func<string, CancellationToken, Task> OnPush { get; init; } = (_, _) => Task.CompletedTask;

        public int Started => _started;

        public async ValueTask Push(string pad, CancellationToken cancellationToken)
        {
            // Counted only when it has begun: a test that sees it moves the clock, and a delay that begins after that never ends.
            var push = OnPush(pad, cancellationToken);
            Interlocked.Increment(ref _started);
            await push;
            Pushed.Enqueue(pad);
        }
    }

    /// <summary>One for each event of a host, as LaunchPad's transports have.</summary>
    private sealed class Pusher<TEvent>(Clients clients, Func<TEvent, string> pad) : IEventPusher<TEvent>
        where TEvent : notnull
    {
        public object EventHost => clients;

        public ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken) => clients.Push(pad(published.Event), cancellationToken);
    }

    private sealed class Homeless : IEventPusher<Launched>
    {
        public object EventHost => throw new InvalidOperationException("It has none.");

        public ValueTask PushAsync(PublishedEvent<Launched> published, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class FailingLogs : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Warning) throw new IOException("The disk is full.");
        }

        public void Dispose() { }
    }

    private sealed class CommitsWhenItStops : IHostedService
    {
        public Func<Task> Commit { get; set; } = () => Task.CompletedTask;

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Commit();
    }
}
