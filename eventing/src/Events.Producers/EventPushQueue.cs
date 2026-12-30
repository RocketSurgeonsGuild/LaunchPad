using System.Runtime.CompilerServices;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes the events of committed changes in the background, so that no commit waits for it with its database connection. Each event host has
///     a queue of its own: its events are pushed one after the other, in the order they were published, and a slow host delays no other.
/// </summary>
internal sealed partial class EventPushQueue : IHostedLifecycleService, IDisposable
{
    // Longer than a client or a backplane that works takes.
    internal static readonly TimeSpan PushTimeout = TimeSpan.FromSeconds(10);

    private readonly EventPushOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;

    private readonly Lock _lock = new();
    // By reference, and only for as long as somebody has the host: a pusher that isn't a singleton has a queue for each instance.
    private readonly ConditionalWeakTable<object, HostQueue> _hosts = [];
    private readonly CancellationTokenSource _stopped = new();
    private bool _isStopped;

    // The options are read here, as a commit must not fail because one of them is wrong.
    public EventPushQueue(IOptions<EventPushOptions> options, TimeProvider timeProvider, ILogger<EventPushQueue> logger) =>
        (_options, _timeProvider, _logger) = (options.Value, timeProvider, logger);

    /// <summary>
    ///     Has an event pushed once its host has pushed those before it. It doesn't wait, and never throws, as the changes are committed.
    /// </summary>
    public void Enqueue<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published)
        where TEvent : notnull
    {
        try
        {
            Add(pusher, published);
        }
        catch (Exception e)
        {
            // A pusher that can't say its event host, or a log that fails, which may do it again.
            try
            {
                LogNotPushed(e, typeof(TEvent), published.Id);
            }
#pragma warning disable RCS1075 // Nothing is left that could be told.
            catch (Exception) { }
#pragma warning restore RCS1075
        }
    }

    private void Add<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published)
        where TEvent : notnull
    {
        var host = pusher.EventHost;
        bool isStopped;
        lock (_lock)
        {
            isStopped = _isStopped;
            var queue = _hosts.GetValue(host, static _ => new());
            if (!isStopped && queue.Events < _options.QueueSize)
            {
                queue.Events++;
                queue.Waiting.Enqueue(new(() => PushCommittedAsync(pusher, published), null));
                if (queue.IsRunning) return;
                queue.IsRunning = true;
                // Without the context of the commit: a push must not join its transaction, or belong to its request.
                ThreadPool.UnsafeQueueUserWorkItem(static run => _ = run.This.RunAsync(run.Queue), (This: this, Queue: queue), false);
                return;
            }
        }

        var hostType = host as Type ?? host.GetType();
        if (isStopped) LogStopped(typeof(TEvent), published.Id, hostType);
        else LogFull(typeof(TEvent), published.Id, hostType, _options.QueueSize);
    }

    /// <summary>
    ///     Pushes an event now, for a publisher who waits for it and hears of a failure. What its host has to push before comes first.
    /// </summary>
    /// <exception cref="TimeoutException">The event was not pushed in time.</exception>
    public Task PushAsync<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull =>
        PushInTimeAsync(pusher, published, PushedAsync(pusher.EventHost), cancellationToken);

    /// <summary>Completes when every event that waits now was pushed or given up.</summary>
    public Task PushedAsync()
    {
        lock (_lock) return Task.WhenAll([.. _hosts.Select(host => Reach(host.Value))]);
    }

    /// <summary>The same for the events of one host.</summary>
    public Task PushedAsync(object host)
    {
        lock (_lock) return _hosts.TryGetValue(host, out var queue) ? Reach(queue) : Task.CompletedTask;
    }

    // Every service has stopped by now, so nothing publishes any more.
    async Task IHostedLifecycleService.StoppedAsync(CancellationToken cancellationToken)
    {
        await PushedAsync().WaitAsync(_options.StopTimeout, _timeProvider, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        Stop();
    }

    Task IHostedLifecycleService.StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    Task IHostedService.StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    Task IHostedLifecycleService.StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    Task IHostedLifecycleService.StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    Task IHostedService.StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>An application can end without having stopped, and what a push needs is disposed with it.</summary>
    public void Dispose() => Stop();

    private void Stop()
    {
        var left = 0;
        lock (_lock)
        {
            if (_isStopped) return;
            _isStopped = true;
            foreach (var (_, queue) in _hosts)
            {
                left += queue.Events + ( queue.IsPushing ? 1 : 0 );
                foreach (var next in queue.Waiting) next.Reached?.TrySetResult();
                queue.Waiting.Clear();
                queue.Events = 0;
            }
        }

        if (left > 0) LogLeft(left);
        // Not disposed, as a push that is on its way has its token.
        _stopped.Cancel();
    }

    // Called with the lock.
    private static Task Reach(HostQueue queue)
    {
        if (!queue.IsRunning) return Task.CompletedTask;
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        queue.Waiting.Enqueue(new(null, reached));
        return reached.Task;
    }

    private async Task RunAsync(HostQueue queue)
    {
        while (true)
        {
            Next next;
            lock (_lock)
            {
                queue.IsRunning = queue.Waiting.TryDequeue(out next);
                queue.IsPushing = next.Push is { };
                if (!queue.IsRunning) return;
                if (queue.IsPushing) queue.Events--;
            }

            next.Reached?.TrySetResult();
            if (next.Push is not { } push) continue;
            // Only the log can fail here, and must not end the pushes of the event host.
            await push().ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // The request may be over or cancelled by now, and what it did is committed: nothing here may stop it or fail it.
    private async Task PushCommittedAsync<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published)
        where TEvent : notnull
    {
        try
        {
            await PushInTimeAsync(pusher, published, Task.CompletedTask, _stopped.Token).ConfigureAwait(false);
        }
        // Counted with those that waited.
        catch (OperationCanceledException) when (_stopped.IsCancellationRequested) { }
        catch (Exception e)
        {
            LogNotPushed(e, typeof(TEvent), published.Id);
        }
    }

    private async Task PushInTimeAsync<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published, Task before, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        using var timeout = new CancellationTokenSource(PushTimeout, _timeProvider);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
        Task? push = null;
        try
        {
            await before.WaitAsync(limit.Token).ConfigureAwait(false);
            limit.Token.ThrowIfCancellationRequested();
            push = pusher.PushAsync(published, limit.Token).AsTask();
            await push.WaitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException e) when (limit.IsCancellationRequested)
        {
            // One that doesn't look at its token is left to itself. It may have failed at this very moment too.
#pragma warning disable CA2025 // Its token is cancelled by now, and stays so when the source is disposed.
            if (push is { }) _ = LogLateAsync(push, cancellationToken.IsCancellationRequested ? LogLevel.Debug : LogLevel.Error, pusher.GetType(), typeof(TEvent), published.Id);
#pragma warning restore CA2025
            cancellationToken.ThrowIfCancellationRequested();
            throw new TimeoutException(
                push is { }
                    ? $"{pusher.GetType()} did not push {typeof(TEvent)} within {PushTimeout.TotalSeconds:0} seconds, so it was given up."
                    : $"{pusher.GetType()} did not push {typeof(TEvent)}, as the events its host had to push before took more than {PushTimeout.TotalSeconds:0} seconds.",
                e
            );
        }
    }

    // Nobody waits for it any more, so nobody else would hear of what it says. After its caller cancelled it, that it failed is no news.
    private async Task LogLateAsync(Task push, LogLevel level, Type pusher, Type eventType, string eventId)
    {
        try
        {
            await push.ConfigureAwait(false);
        }
        // It looked at its token after all.
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            LogFailedLate(level, e, pusher, eventType, eventId);
        }
    }

    [LoggerMessage(LogLevel.Error, "{EventType} ({CloudEventId}) was committed, but an event host could not push it to its clients")]
    private partial void LogNotPushed(Exception exception, Type eventType, string cloudEventId);

    [LoggerMessage("{Pusher} was given up while it pushed {EventType} ({CloudEventId}), and failed later")]
    private partial void LogFailedLate(LogLevel level, Exception exception, Type pusher, Type eventType, string cloudEventId);

    [LoggerMessage(LogLevel.Warning, "{EventType} ({CloudEventId}) was committed, but not pushed to the clients of {EventHost}, as {QueueSize} events wait for that already")]
    private partial void LogFull(Type eventType, string cloudEventId, Type eventHost, int queueSize);

    [LoggerMessage(LogLevel.Warning, "{EventType} ({CloudEventId}) was committed, but not pushed to the clients of {EventHost}, as the application has stopped")]
    private partial void LogStopped(Type eventType, string cloudEventId, Type eventHost);

    [LoggerMessage(LogLevel.Warning, "The application stopped before {Count} committed events were pushed to clients")]
    private partial void LogLeft(int count);

    /// <summary>An event to push, or somebody who waits for those before it.</summary>
    private readonly record struct Next(Func<Task>? Push, TaskCompletionSource? Reached);

    private sealed class HostQueue
    {
        public Queue<Next> Waiting { get; } = [];

        /// <summary>How many of those that wait are events.</summary>
        public int Events { get; set; }

        public bool IsRunning { get; set; }

        public bool IsPushing { get; set; }
    }
}
