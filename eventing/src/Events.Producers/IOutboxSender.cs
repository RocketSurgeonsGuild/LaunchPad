namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Sends the committed events of one outbox to their brokers, wherever the outbox is kept. An application has one for each of its outboxes:
///     ask for an <see cref="IEnumerable{T}" /> of it.
/// </summary>
/// <remarks>
///     <para>
///         A background service calls <see cref="SendBatchAsync" /> for as long as the application runs, unless
///         <see cref="OutboxOptions.SendInBackground" /> is off. Whatever runs now and then, such as a timer, calls <see cref="SendAllAsync" />.
///         Both can run at the same time, in one application or in several: the one that holds the outbox's lease sends.
///     </para>
///     <para>
///         An event is sent at least once: whoever dies after it sent an event and before it deleted the message leaves it to the next one, which
///         sends it again with the same ID.
///     </para>
/// </remarks>
[PublicAPI]
public interface IOutboxSender
{
    /// <summary>
    ///     The outbox's name, for logs: with Entity Framework Core, the type of the DbContext.
    /// </summary>
    string Outbox { get; }

    /// <summary>
    ///     Checks the settings of the outbox and of what it sends with. The application does it when it starts, whoever sends.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when they were checked.</returns>
    /// <exception cref="InvalidOperationException">Sending can take longer than the lease lasts, or the database lacks a setting the outbox needs.</exception>
    /// <exception cref="NotSupportedException">The outbox can't be sent from the application's database.</exception>
    Task VerifyAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Sends the next events, if this sender has the outbox's lease or can get it, and keeps the lease.
    /// </summary>
    /// <remarks>
    ///     An event that can't be sent stays in the outbox and is no exception; the exceptions are the database's.
    /// </remarks>
    /// <param name="cancellationToken">
    ///     The cancellation token. What is on its way to the broker is still waited for, for <see cref="IEventSender.MaxSendDuration" /> at most,
    ///     and nothing else is sent.
    /// </param>
    /// <returns>How long to wait before the next call; nothing when there may be more events to send now.</returns>
    /// <exception cref="OperationCanceledException">It was cancelled before it had sent the events it read, which stay in the outbox.</exception>
    Task<TimeSpan> SendBatchAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Sends every event that waits, and gives the lease up. It does nothing when another sender has the lease.
    /// </summary>
    /// <remarks>
    ///     An event that can't be sent stays in the outbox for the next call and is no exception; the exceptions are the database's.
    /// </remarks>
    /// <param name="cancellationToken">
    ///     The cancellation token. What is on its way to the broker is still waited for, for <see cref="IEventSender.MaxSendDuration" /> at most,
    ///     and nothing else is sent.
    /// </param>
    /// <returns>A task that completes when there is nothing left that can be sent now.</returns>
    /// <exception cref="OperationCanceledException">It was cancelled before it had sent everything. What is left stays in the outbox.</exception>
    Task SendAllAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Gives the lease up, so that another sender doesn't wait for it to end. When that fails it is logged.
    /// </summary>
    /// <returns>A task that completes when the lease was given up.</returns>
    Task ReleaseAsync();
}
