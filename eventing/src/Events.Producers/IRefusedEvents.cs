namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The events of one outbox that the broker refused, such as one that is too large for its topic. They stay in the outbox for
///     <see cref="OutboxOptions.RefusedRetention" />, and are sent again only when the application asks for it here. An application has one for each
///     of its outboxes: ask for an <see cref="IEnumerable{T}" /> of it when there are several.
/// </summary>
/// <remarks>
///     An event that could not be sent for another reason, such as a broker that is away or a topic that is missing, isn't refused: it is tried
///     again until it is sent.
/// </remarks>
[PublicAPI]
public interface IRefusedEvents
{
    /// <summary>
    ///     The outbox's name: with Entity Framework Core, the type of the DbContext.
    /// </summary>
    string Outbox { get; }

    /// <summary>
    ///     Lists the refused events, the ones first that were refused first. <see cref="OutboxMessage.RefusedReason" /> says why, and
    ///     <see cref="OutboxMessage.RefusedAt" /> when.
    /// </summary>
    /// <param name="count">The most events to return. Fewer than that means there are no others.</param>
    /// <param name="after">The last event of the call before, to go on behind it, or null to begin.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The events. One that two event hosts list is there once for each host that refused it.</returns>
    Task<IReadOnlyList<OutboxMessage>> ListAsync(int count = 100, OutboxMessage? after = null, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Has one refused event sent again, with the ID it was published with, on every event host whose broker refused it.
    /// </summary>
    /// <remarks>
    ///     It doesn't wait until the event is sent: whatever sends the outbox does that next. An event that is refused again is back in the list.
    /// </remarks>
    /// <param name="eventId">The event's ID, <see cref="OutboxMessage.EventId" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether there was such a refused event.</returns>
    Task<bool> ResendAsync(string eventId, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Has every refused event sent again, each with the ID it was published with.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many there were, one for each event and event host.</returns>
    Task<int> ResendAllAsync(CancellationToken cancellationToken = default);
}
