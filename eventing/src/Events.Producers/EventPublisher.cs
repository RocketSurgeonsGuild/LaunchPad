using System.Diagnostics;
using System.Runtime.ExceptionServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

internal sealed partial class EventPublisher(IServiceProvider services, EventPushQueue queue, TimeProvider timeProvider, ILogger<EventPublisher> logger) : IEventPublisher
{
    public async ValueTask PublishAsync<TEvent>(TEvent @event, EventPublishOptions? options, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(@event);
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now).ToString();
        using var activity = SendingInstrumentation.StartPublish(typeof(TEvent), id);
        // The caller's trace when nothing listens to events, so the event still carries one.
        var trace = ( activity ?? Activity.Current ) is { IdFormat: ActivityIdFormat.W3C } current ? current : null;
        var published = new PublishedEvent<TEvent> { Id = id, Time = now, TraceParent = trace?.Id, TraceState = trace?.TraceStateString, Options = options, Event = @event };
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

        var pushes = pushers is [] ? null : new EventPushes(
            typeof(TEvent),
            published.Id,
            () =>
            {
                foreach (var pusher in pushers) queue.Enqueue(pusher, published);
            }
        );
        // An outbox that fails to keep the event never reports a commit, so the event isn't pushed either: nobody could say whether it happened.
        var failures = await ForEachAsync(outboxes, outbox => outbox.AddAsync(published, pushes?.WaitForCommit(), cancellationToken), cancellationToken)
           .ConfigureAwait(false);
        if (pushes is { })
        {
            if (outboxes is []) JoinTransactions(pushes);
            if (pushes.Release()) failures.AddRange(await PushAsync(pushers, published, cancellationToken).ConfigureAwait(false));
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

    // All at once, as a slow host must not keep the event from the others.
    private async ValueTask<List<Exception>> PushAsync<TEvent>(IEventPusher<TEvent>[] pushers, PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var pushes = pushers.Select(pusher => queue.PushAsync(pusher, published, cancellationToken)).ToArray();
        await Task.WhenAll(pushes).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        return await ForEachAsync(pushes, push => new(push), cancellationToken).ConfigureAwait(false);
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
}
