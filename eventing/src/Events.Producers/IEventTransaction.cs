namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Knows whether the scope an event is published in has a transaction open, so that an event no outbox keeps, because only hosts over a
///     client transport list it, still waits for the commit. A package for a database can register one, as a scoped service.
/// </summary>
/// <remarks>
///     It is not asked about an event an outbox keeps: the <see cref="IEventOutbox{TEvent}" /> says itself when that is committed.
/// </remarks>
[PublicAPI]
public interface IEventTransaction
{
    /// <summary>
    ///     Makes an event wait for the transaction that is open now.
    /// </summary>
    /// <param name="commit">What to call once the transaction is committed, and never when it is rolled back.</param>
    /// <returns>Whether there is a transaction to wait for. False when none is open, and the event is pushed at once.</returns>
    bool TryJoin(EventCommit commit);
}
