namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Handles each event an event host receives once, however often it is delivered: it records the event together with the changes of its
///     handler, and skips one it has recorded already. A package for a database implements it, and the behavior LaunchPad writes into a Keryx
///     host asks for it once the event is valid.
/// </summary>
/// <remarks>
///     A service of the delivery's scope, and one for each subscription an event is received from: two of an application's subscriptions can get
///     the same event, and both handle it. Without one for its subscription an event is handled as often as it is delivered.
/// </remarks>
/// <typeparam name="TRequest">The request of the received event.</typeparam>
/// <typeparam name="TResponse">What its handler answers, an <see cref="Outcome" />.</typeparam>
[PublicAPI]
public interface IEventInbox<TRequest, TResponse>
{
    /// <summary>
    ///     The subscription whose events this is for.
    /// </summary>
    string Subscription { get; }

    /// <summary>
    ///     Runs the handler of an event in a transaction that records the event too, unless it is recorded already. The transaction is committed
    ///     only when the handler answers <see cref="Done" />. After any other answer or an exception nothing of it is left, and the event can be
    ///     delivered again.
    /// </summary>
    /// <param name="eventId">The ID of the event's publish.</param>
    /// <param name="source">Which application published it, or null when the message doesn't say.</param>
    /// <param name="handler">The rest of the pipeline. It is called once at most.</param>
    /// <param name="cancellationToken">Cancelled when the handler has to stop.</param>
    /// <returns>What the handler answered, or <see cref="Done" /> for an event that was handled before.</returns>
    ValueTask<TResponse> HandleAsync(string eventId, string? source, Func<CancellationToken, ValueTask<TResponse>> handler, CancellationToken cancellationToken);
}
