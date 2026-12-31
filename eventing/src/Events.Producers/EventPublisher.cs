using System.Diagnostics;
using System.Runtime.ExceptionServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

internal sealed partial class EventPublisher(IServiceProvider services, TimeProvider timeProvider, ILogger<EventPublisher> logger) : IEventPublisher
{
    // Longer than a client or a backplane that works takes, as a commit waits for it.
    internal static readonly TimeSpan PushTimeout = TimeSpan.FromSeconds(10);

    public async ValueTask PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(@event);
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now).ToString();
        using var activity = SendingInstrumentation.StartPublish(typeof(TEvent), id);
        // The caller's trace when nothing listens to events, so the event still carries one.
        var trace = ( activity ?? Activity.Current ) is { IdFormat: ActivityIdFormat.W3C } current ? current : null;
        var published = new PublishedEvent<TEvent> { Id = id, Time = now, TraceParent = trace?.Id, TraceState = trace?.TraceStateString, Event = @event };
        try
        {
            await SendAsync(published, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(activity, e);
            throw;
        }
    }

    private async ValueTask SendAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var outboxes = services.GetServices<IEventOutbox<TEvent>>().ToArray();
        // Taken from the scope now, which can be gone when a transaction another scope opened is committed.
        var pushers = services.GetServices<IEventPusher<TEvent>>().ToArray();
        if (outboxes is [] && pushers is [])
        {
            LogNotListed(typeof(TEvent));
            return;
        }

        var pushes = pushers is [] ? null : new EventPushes(typeof(TEvent), published.Id, giveUp => PushCommittedAsync(pushers, published, giveUp));
        // An outbox that fails to keep the event never reports a commit, so the event isn't pushed either: nobody could say whether it happened.
        var failures = await ForEachAsync(outboxes, outbox => outbox.AddAsync(published, pushes?.WaitForCommit(), cancellationToken), cancellationToken)
           .ConfigureAwait(false);
        if (pushes is { })
        {
            if (outboxes is []) JoinTransactions(pushes);
            if (pushes.Release()) failures.AddRange(await ForEachAsync(pushers, pusher => pusher.PushAsync(published, cancellationToken), cancellationToken).ConfigureAwait(false));
        }

        if (failures is [var only]) ExceptionDispatchInfo.Throw(only);
        if (failures is not []) throw new AggregateException($"{failures.Count} event hosts could not take {typeof(TEvent)}.", failures);
    }

    private void JoinTransactions(EventPushes pushes)
    {
        foreach (var transaction in services.GetServices<IEventTransaction>())
        {
            var commit = pushes.WaitForCommit();
            if (!transaction.TryJoin(commit)) pushes.Release();
        }
    }

    // The request may be over or cancelled by now, and what it did is committed: nothing here may stop it or fail it.
    private async ValueTask PushCommittedAsync<TEvent>(IEventPusher<TEvent>[] pushers, PublishedEvent<TEvent> published, CancellationToken giveUp)
        where TEvent : notnull
    {
        foreach (var failure in await ForEachAsync(pushers, pusher => PushInTimeAsync(pusher, published, giveUp), CancellationToken.None).ConfigureAwait(false))
        {
            LogNotPushed(failure, typeof(TEvent), published.Id);
        }
    }

    private async ValueTask PushInTimeAsync<TEvent>(IEventPusher<TEvent> pusher, PublishedEvent<TEvent> published, CancellationToken giveUp)
        where TEvent : notnull
    {
        using var timeout = new CancellationTokenSource(PushTimeout, timeProvider);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, giveUp);
        try
        {
            // One that doesn't look at its token is left to itself.
            await pusher.PushAsync(published, limit.Token).AsTask().WaitAsync(limit.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException e) when (limit.IsCancellationRequested)
        {
            throw new TimeoutException($"{pusher.GetType()} did not push it in time.", e);
        }
    }

    // One host that fails doesn't keep the event from the others.
    private static async ValueTask<List<Exception>> ForEachAsync<THost>(THost[] hosts, Func<THost, ValueTask> send, CancellationToken cancellationToken)
    {
        List<Exception> failures = [];
        foreach (var host in hosts)
        {
            try
            {
                await send(host).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                failures.Add(e);
            }
        }

        return failures;
    }

    [LoggerMessage(LogLevel.Debug, "{EventType} was published, but no event host lists it")]
    private partial void LogNotListed(Type eventType);

    [LoggerMessage(LogLevel.Error, "{EventType} ({CloudEventId}) was committed, but an event host could not push it to its clients")]
    private partial void LogNotPushed(Exception exception, Type eventType, string cloudEventId);
}
