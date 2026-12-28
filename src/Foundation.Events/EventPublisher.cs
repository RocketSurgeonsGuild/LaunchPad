using System.Diagnostics;
using System.Runtime.ExceptionServices;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

internal sealed partial class EventPublisher(IServiceProvider services, TimeProvider timeProvider, ILogger<EventPublisher> logger) : IEventPublisher
{
    public async ValueTask PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(@event);
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var id = Guid.CreateVersion7(now).ToString();
        using var activity = EventsInstrumentation.StartPublish(typeof(TEvent), id);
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
        // The outboxes first: what they keep can still be rolled back, and a push can't.
        var hosts = services.GetServices<IEventOutbox<TEvent>>()
                            .Select(outbox => (Func<ValueTask>)( () => outbox.AddAsync(published, cancellationToken) ))
                            .Concat(services.GetServices<IEventPusher<TEvent>>().Select(pusher => (Func<ValueTask>)( () => pusher.PushAsync(published, cancellationToken) )));
        var count = 0;
        List<Exception>? failures = null;
        foreach (var send in hosts)
        {
            count++;
            try
            {
                await send().ConfigureAwait(false);
            }
            // One host that fails doesn't keep the event from the others.
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                ( failures ??= [] ).Add(e);
            }
        }

        if (count == 0) LogNotListed(typeof(TEvent));
        if (failures is [var only]) ExceptionDispatchInfo.Throw(only);
        if (failures is { }) throw new AggregateException($"{failures.Count} event hosts could not take {typeof(TEvent)}.", failures);
    }

    [LoggerMessage(LogLevel.Debug, "{EventType} was published, but no event host lists it")]
    private partial void LogNotListed(Type eventType);
}
