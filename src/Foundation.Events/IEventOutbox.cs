namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Keeps a published event together with the application's own changes, to be sent once they are committed. LaunchPad's analyzer registers
///     one for each event an event host over a broker lists; an application publishes with <see cref="IEventPublisher" /> instead.
/// </summary>
/// <remarks>
///     <para>It is called before anything is committed. An event whose changes are rolled back, or never saved, is never sent.</para>
///     <para>
///         An event can be listed by hosts that push it to connected clients too. They wait for the same commit, and only the outbox knows when
///         that is, so it has to say so.
///     </para>
/// </remarks>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public interface IEventOutbox<TEvent>
    where TEvent : notnull
{
    /// <summary>
    ///     Adds an event to the changes the application is about to save.
    /// </summary>
    /// <param name="published">The event, with the ID, time and trace of its publish.</param>
    /// <param name="commit">
    ///     What to call once the changes are committed, and never when they aren't: it pushes the event to connected clients. Null when no host
    ///     pushes the event, and there is nothing to call.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the event will be saved with the application's changes.</returns>
    ValueTask AddAsync(PublishedEvent<TEvent> published, EventCommit? commit, CancellationToken cancellationToken);
}
