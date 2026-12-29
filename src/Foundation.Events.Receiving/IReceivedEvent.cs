namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What every <see cref="Received{TEvent}" /> knows about its message, whatever the event. A Keryx behavior that is only for received
///     events constrains its request to it.
/// </summary>
[PublicAPI]
public interface IReceivedEvent
{
    /// <summary>
    ///     The ID of the publish, the same for every delivery of the event. It is unique for one <see cref="Source" />.
    /// </summary>
    string Id { get; }

    /// <summary>
    ///     Which application published the event, as a CloudEvents <c>source</c>, or null when the message doesn't say it.
    /// </summary>
    string? Source { get; }

    /// <summary>
    ///     The subscription the event was received from, as the event host that receives it names it, or null when no event host did.
    /// </summary>
    string? Subscription { get; }

    /// <summary>
    ///     When the event was published, or null when the message doesn't say it.
    /// </summary>
    DateTimeOffset? Time { get; }

    /// <summary>
    ///     How often the event was delivered, this delivery included: 1 for the first.
    /// </summary>
    int DeliveryCount { get; }
}
