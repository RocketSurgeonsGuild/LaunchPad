namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Where an inbox is kept, as the one that cleans and counts it sees it. A package for a database implements it, and registers it with
///     <see cref="InboxRegistrationExtensions.TryAddInbox" />.
/// </summary>
/// <remarks>
///     Recording an event is not part of it, as each database has its own way to do that with the handler's changes: that is an
///     <see cref="IEventInbox{TRequest}" />.
/// </remarks>
[PublicAPI]
public interface IInboxStore
{
    /// <summary>
    ///     Checks that the inbox can be kept in this database at all, when the application starts. The database may not be reachable yet, which
    ///     is no reason to fail.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when it was checked.</returns>
    /// <exception cref="NotSupportedException">The application is set up with a database the store doesn't support.</exception>
    /// <exception cref="InvalidOperationException">The database lacks a setting it needs.</exception>
    Task VerifyAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes events that were handled longer ago than <paramref name="retention" />, by the store's clock. Several instances can do it at
    ///     once.
    /// </summary>
    /// <param name="retention">How long an event stays.</param>
    /// <param name="count">The most events to delete.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>How many were deleted. Fewer than <paramref name="count" /> means there are no others, or that another instance is deleting them.</returns>
    Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken);

    /// <summary>
    ///     Counts the events, for the metrics of the inbox. It is called again and again by every instance, so it must not read more than it needs
    ///     for its answer.
    /// </summary>
    /// <param name="most">Where to stop counting. An inbox that has more says this many.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>What is in the inbox.</returns>
    Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken);
}
