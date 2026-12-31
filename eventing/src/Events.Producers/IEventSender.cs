namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Sends one event of one event host to a broker. A transport implements it, and an outbox calls it for the events that are committed.
/// </summary>
[PublicAPI]
public interface IEventSender
{
    /// <summary>
    ///     The longest one call of <see cref="SendAsync" /> can take, whatever the broker does. An outbox only sends while it is sure to be the
    ///     one that sends for at least this long.
    /// </summary>
    TimeSpan MaxSendDuration { get; }

    /// <summary>
    ///     Sends as many of the events as one request to the broker can hold, from the first one on.
    /// </summary>
    /// <param name="events">The events, at least one, in the order they were saved. They all have the same name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many events the broker has taken, counted from the first; at least one.</returns>
    /// <exception cref="EventRefusedException">
    ///     The first event itself can't be sent, now or later. Any other exception says nothing about the event: the broker can't be reached or
    ///     isn't set up for it, and the event has to be sent again.
    /// </exception>
    ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken);
}
