namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Where an outbox is kept, as the one that sends it sees it: the committed messages, and the lease that says which instance of the
///     application sends them. A package for a database implements it, and registers it with
///     <see cref="OutboxRegistrationExtensions.TryAddOutbox" />.
/// </summary>
/// <remarks>
///     <para>
///         Putting messages in is not part of it, as each database has its own way to save them with the application's changes: that is an
///         <see cref="IEventOutbox{TEvent}" />.
///     </para>
///     <para>
///         Every time it compares or stores has to come from one clock, the database's: the clocks of two instances can disagree by more than the
///         lease. It is called by one caller at a time, except for <see cref="ReadRefusedAsync" /> and <see cref="ResendRefusedAsync" />, which the
///         application can call whenever it wants to, and <see cref="MeasureAsync" />.
///     </para>
/// </remarks>
[PublicAPI]
public interface IOutboxStore
{
    /// <summary>
    ///     Checks that the outbox can be sent from this database at all, when the application starts. The database may not be reachable yet, which
    ///     is no reason to fail.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when it was checked.</returns>
    /// <exception cref="NotSupportedException">The application is set up with a database the store doesn't support.</exception>
    /// <exception cref="InvalidOperationException">The database lacks a setting it needs.</exception>
    Task VerifyAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Takes the lease when nobody has it or it has ended, or renews it when <paramref name="holder" /> has it. Of several instances that ask at
    ///     once only one may get it.
    /// </summary>
    /// <param name="holder">Who asks: an ID each sender makes for itself.</param>
    /// <param name="duration">How long the lease lasts from now on.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether <paramref name="holder" /> has the lease now.</returns>
    Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken);

    /// <summary>
    ///     Ends the lease, so that another instance doesn't wait for it to run out. It does nothing when <paramref name="holder" /> doesn't have it.
    /// </summary>
    /// <param name="holder">Who gives it up.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the lease has ended.</returns>
    Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the first messages to send, in their order: committed, and not refused.
    /// </summary>
    /// <param name="count">The most messages to return. Fewer than that means there are no others.</param>
    /// <param name="except">The events to leave out.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The messages.</returns>
    Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes messages that were sent. One that is gone already is no error.
    /// </summary>
    /// <param name="messages">The messages, as <see cref="ReadAsync" /> returned them.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when none of them is read again.</returns>
    Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken);

    /// <summary>
    ///     Sets a message aside that the broker refused: it stays, with <see cref="OutboxMessage.RefusedAt" /> and
    ///     <see cref="OutboxMessage.RefusedReason" />, and is not read again.
    /// </summary>
    /// <param name="message">The message, as <see cref="ReadAsync" /> returned it.</param>
    /// <param name="reason">Why the broker refused it.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the message is set aside.</returns>
    Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken);

    /// <summary>
    ///     Records that a message could not be sent: it adds one to <see cref="OutboxMessage.Attempts" />, and the message is read again.
    /// </summary>
    /// <param name="message">The message, as <see cref="ReadAsync" /> returned it.</param>
    /// <param name="isReported">Whether to set <see cref="OutboxMessage.ReportedAt" />, as the failure is logged as an error now.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when it was recorded.</returns>
    Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads refused messages, the ones first that were refused first.
    /// </summary>
    /// <param name="count">The most messages to return. Fewer than that means there are no others.</param>
    /// <param name="after">The last message of the call before, to go on behind it, or null to begin.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The messages.</returns>
    Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken);

    /// <summary>
    ///     Makes refused messages ones that <see cref="ReadAsync" /> returns again, as they were before they failed for the first time: without
    ///     <see cref="OutboxMessage.RefusedAt" />, <see cref="OutboxMessage.RefusedReason" />, <see cref="OutboxMessage.Attempts" /> and
    ///     <see cref="OutboxMessage.ReportedAt" />.
    /// </summary>
    /// <param name="eventId">The ID of the event, of which each event host has a message, or null for every refused message.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many messages there were.</returns>
    Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes the messages that were refused longest ago.
    /// </summary>
    /// <param name="retention">How long ago they have to have been refused, by the store's clock.</param>
    /// <param name="count">The most messages to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many were deleted. Fewer than <paramref name="count" /> means there are no others.</returns>
    Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken);

    /// <summary>
    ///     Counts the messages, for the metrics and the health check of the outbox. It is called again and again, also by instances that send
    ///     nothing, so it must not read more than it needs for its answer.
    /// </summary>
    /// <param name="most">Where to stop counting. An outbox that has more says this many.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What is in the outbox.</returns>
    Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken);
}
