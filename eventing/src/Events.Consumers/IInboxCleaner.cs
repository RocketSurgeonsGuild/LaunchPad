namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Deletes from one inbox the events that were handled longer ago than <see cref="InboxOptions.Retention" />. LaunchPad registers one for
///     each inbox, which the background service calls unless <see cref="InboxOptions.CleanInBackground" /> is off, or
///     the timer of an Azure Functions application in its place.
/// </summary>
[PublicAPI]
public interface IInboxCleaner
{
    /// <summary>
    ///     The inbox's name.
    /// </summary>
    string Inbox { get; }

    /// <summary>
    ///     Checks that the inbox can be kept in the application's database at all.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when it was checked.</returns>
    /// <exception cref="NotSupportedException">The application is set up with a database the inbox doesn't support.</exception>
    /// <exception cref="InvalidOperationException">The database lacks a setting it needs.</exception>
    Task VerifyAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes every event that is too old.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when none is left.</returns>
    Task CleanAsync(CancellationToken cancellationToken);
}
