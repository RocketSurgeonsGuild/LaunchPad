namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over
///     a client transport lists; an application publishes with <see cref="IEventPublisher" /> instead.
/// </summary>
/// <remarks>
///     It is called when nothing can be rolled back any more. It must not wait for a client, and a push can be lost: a client that is not
///     connected, or that can't keep up, does not get the event.
/// </remarks>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public interface IEventPusher<TEvent>
    where TEvent : notnull
{
    /// <summary>
    ///     Pushes an event to the clients that are connected now.
    /// </summary>
    /// <param name="published">The event, with the ID and time of its publish.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the event is on its way to every client.</returns>
    ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken);
}
