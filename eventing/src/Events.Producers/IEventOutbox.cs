namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers
///     one for each event an event host over a broker lists; an application publishes with <see cref="IEventPublisher" /> instead.
/// </summary>
/// <remarks>
///     It is called before anything is committed. An event whose changes are rolled back, or never saved, is never sent.
/// </remarks>
[PublicAPI]
public interface IEventOutbox
{
    /// <summary>
    ///     Whether the outbox keeps an event: its event host lists it. The publisher asks for each event, and only adds one that is kept.
    /// </summary>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>Whether <see cref="AddAsync" /> takes the event.</returns>
    bool CanSend<TEvent>()
        where TEvent : IEvent;

    /// <summary>
    ///     Adds an event to the changes the application is about to save.
    /// </summary>
    /// <param name="published">The event, with the ID, time and trace of its publish.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>A task that completes when the event will be saved with the application's changes.</returns>
    ValueTask AddAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent;
}
