using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

internal sealed partial class EventPublisher(IEnumerable<IEventOutbox> eventOutboxes, TimeProvider timeProvider, ILogger<EventPublisher> logger) : IEventPublisher
{
    public ValueTask PublishAsync<TEvent>(TEvent @event, EventPublishOptions? options, CancellationToken cancellationToken)
        where TEvent : IEvent =>
        Publishing.RunAsync("publish", @event, options, timeProvider, AddAsync, cancellationToken);

    private async ValueTask AddAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        var outboxes = eventOutboxes.Where(static outbox => outbox.CanSend<TEvent>()).ToArray();
        if (outboxes is []) LogNotListed(typeof(TEvent));
        // One after the other, as they can share a DbContext.
        await Publishing.ForEachAsync(outboxes, outbox => outbox.AddAsync(published, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(LogLevel.Debug, "{EventType} was published, but no event host over a broker lists it; clients get what IEventPusher pushes")]
    private partial void LogNotListed(Type eventType);
}
