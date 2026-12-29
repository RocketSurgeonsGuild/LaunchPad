namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Hands each delivery of one event to its handler. A broker's transport calls it and settles the message as the outcome says.
///     <c>Rocket.Surgery.LaunchPad.Foundation.Events.Receiving</c> has the one that sends the event through Keryx.
/// </summary>
[PublicAPI]
public interface IEventReceiver
{
    /// <summary>
    ///     Handles one delivery, in a service scope of its own.
    /// </summary>
    /// <param name="incoming">The delivery.</param>
    /// <param name="cancellationToken">Cancelled when the message can no longer be settled, or the application can't wait any longer.</param>
    /// <returns>What becomes of the message. An exception means that it is delivered again.</returns>
    ValueTask<Outcome> ReceiveAsync(IncomingEvent incoming, CancellationToken cancellationToken);
}
