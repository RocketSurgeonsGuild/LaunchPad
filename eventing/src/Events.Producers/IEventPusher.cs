namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes an event to the clients that are connected to one event host. LaunchPad's analyzer registers one for each event an event host over
///     a client transport lists; an application publishes with <see cref="IEventPublisher" /> instead.
/// </summary>
/// <remarks>
///     <para>
///         It is called when nothing can be rolled back any more: at once when the event is published outside any transaction, and in the
///         background after the commit otherwise. The scope that published the event can have ended by then, so a pusher is best a singleton.
///     </para>
///     <para>
///         It must not wait for a client, and a push can be lost: a client that is not connected, or that can't keep up, does not get the event,
///         and neither does anyone when the process dies right after the commit. When too many events wait for a slow host, the next are not pushed (<see cref="EventPushOptions.QueueSize" />).
///     </para>
///     <para>
///         It must not publish an event of its own event host and wait for that: such an event waits for the push that publishes it.
///     </para>
/// </remarks>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public interface IEventPusher<TEvent>
    where TEvent : notnull
{
    /// <summary>
    ///     What the pushers of one event host have in common, such as the object that knows its clients. After a commit the events of one host are
    ///     pushed one after the other, in the order they were published, and those of different hosts at the same time. By default it is the
    ///     pusher itself, which is right for a singleton that pushes every event of its host. Each other object is an event host of its own, so
    ///     pushers that are made anew for each scope have to name one that isn't.
    /// </summary>
    object EventHost => this;

    /// <summary>
    ///     Pushes an event to the clients that are connected now.
    /// </summary>
    /// <param name="published">The event, with the ID and time of its publish.</param>
    /// <param name="cancellationToken">Cancelled when the push takes too long, and with the publisher's token when the event is pushed at once. After a commit the request's token has no say.</param>
    /// <returns>A task that completes when the event is on its way to every client.</returns>
    ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken);
}
