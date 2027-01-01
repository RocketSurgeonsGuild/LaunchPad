using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

internal sealed partial class EventPusher(IEnumerable<IEventPushTransport> transports, TimeProvider timeProvider, ILogger<EventPusher> logger) : IEventPusher
{
    private readonly IEventPushTransport[] _transports = [.. transports];

    public ValueTask PushAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : IEvent =>
        Publishing.RunAsync("push", @event, null, timeProvider, SendAsync, cancellationToken);

    private async ValueTask SendAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        // All at once, as a slow host must not keep the event from the others.
        var pushes = _transports.Where(static transport => transport.CanPush<TEvent>()).Select(transport => PushAsync(transport, published, cancellationToken)).ToArray();
        if (pushes is []) LogNotListed(typeof(TEvent));
        await Publishing.ForEachAsync(pushes, static push => new(push), cancellationToken).ConfigureAwait(false);
    }

    // One that throws before it returns a task is no different from one that fails.
    private static async Task PushAsync<TEvent>(IEventPushTransport transport, PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent =>
        await transport.PushAsync(published, cancellationToken).ConfigureAwait(false);

    [LoggerMessage(LogLevel.Debug, "{EventType} was pushed, but no event host over server-sent events or SignalR lists it")]
    private partial void LogNotListed(Type eventType);
}
