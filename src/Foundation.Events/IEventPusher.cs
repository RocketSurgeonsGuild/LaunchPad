namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over
///     a client transport lists; an application publishes with <see cref="IEventPublisher" /> instead.
/// </summary>
/// <remarks>
///     <para>
///         It is called when nothing can be rolled back any more: at once when the event is published outside any transaction, and after the
///         commit otherwise. The scope that published the event can have ended by then, so a pusher is best a singleton.
///     </para>
///     <para>
///         It must not wait for a client, and a push can be lost: a client that is not connected, or that can't keep up, does not get the event,
///         and neither does anyone when the process dies right after the commit.
///     </para>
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
    /// <param name="cancellationToken">The publisher's token when the event is pushed at once. After a commit it is one that is cancelled when the push takes too long, and never the request's.</param>
    /// <returns>A task that completes when the event is on its way to every client.</returns>
    ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken);
}
