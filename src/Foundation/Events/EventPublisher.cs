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
            await PushAsync(published, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(activity, e);
            throw;
        }
    }

    private async ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        var hosts = 0;
        List<Exception>? failures = null;
        foreach (var pusher in services.GetServices<IEventPusher<TEvent>>())
        {
            hosts++;
            try
            {
                await pusher.PushAsync(published, cancellationToken).ConfigureAwait(false);
            }
            // One host that fails doesn't keep the event from the others.
            catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                ( failures ??= [] ).Add(e);
            }
        }

        if (hosts == 0) LogNotListed(typeof(TEvent));
        if (failures is [var only]) ExceptionDispatchInfo.Throw(only);
        if (failures is { }) throw new AggregateException($"{failures.Count} event hosts could not take {typeof(TEvent)}.", failures);
    }

    [LoggerMessage(LogLevel.Debug, "{EventType} was published, but no event host lists it")]
    private partial void LogNotListed(Type eventType);
}
