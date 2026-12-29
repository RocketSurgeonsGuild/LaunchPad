namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     How the outbox and the inbox treat the database of a DbContext.
/// </summary>
[PublicAPI]
public sealed class EventsDatabaseOptions
{
    /// <summary>
    ///     Whether to check, when the application starts, that a query of the database neither sees what another transaction has not committed yet
    ///     nor waits for it; true by default. The check writes a row to the table of the outbox's lease in a transaction that it rolls back. The
    ///     outbox sends events before they are committed on a database that shows them, and stops the application's writers on one that waits, so
    ///     turn it off only for a database that is known to do neither and can't be checked so.
    /// </summary>
    public bool CheckIsolation { get; set; } = true;
}
