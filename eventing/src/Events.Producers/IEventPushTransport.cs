namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes the events of one event host to the clients that are connected to it. LaunchPad's analyzer registers one for each event host over a
///     client transport, and <see cref="IEventPusher" /> calls it; an application calls that.
/// </summary>
/// <remarks>
///     It is a singleton, and can be called for several events at once. It must not wait for a client: one that can't keep up doesn't get the
///     event.
/// </remarks>
[PublicAPI]
public interface IEventPushTransport
{
    /// <summary>
    ///     Whether the event host sends an event. The pusher asks for each event, and only hands over one that the host lists.
    /// </summary>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>Whether <see cref="PushAsync" /> takes the event.</returns>
    bool CanPush<TEvent>()
        where TEvent : IEvent;

    /// <summary>
    ///     Pushes an event to the clients that are connected now.
    /// </summary>
    /// <param name="published">The event, with the ID and time of its push.</param>
    /// <param name="cancellationToken">The token of whoever pushes the event.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>A task that completes when the event is on its way to every client.</returns>
    ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent;
}
