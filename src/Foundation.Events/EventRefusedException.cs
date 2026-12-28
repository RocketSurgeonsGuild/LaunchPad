namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     An event that can never be sent as it is, for example because it is larger than the broker allows. An <see cref="IEventSender" /> throws
///     it, and an outbox then sets the event aside instead of sending it again.
/// </summary>
/// <param name="message">Why the event can't be sent.</param>
/// <param name="innerException">What the broker's client reported.</param>
[PublicAPI]
public sealed class EventRefusedException(string message, Exception? innerException = null) : Exception(message, innerException);
