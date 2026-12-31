namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What the handler of a received event answers, which says what becomes of the message: <see cref="Done" />, <see cref="Retry" /> or
///     <see cref="Reject" />. A handler that throws means <see cref="Retry" />, but for a
///     refusal, which means <see cref="Reject" /> (<see cref="RejectReasons.Refused" />).
/// </summary>
[PublicAPI]
public readonly union Outcome(Done, Retry, Reject);

/// <summary>The event is handled, and the message is taken off the subscription.</summary>
[PublicAPI]
public sealed record Done;

/// <summary>
///     The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its
///     dead-letter queue after the last one it allows.
/// </summary>
/// <param name="Delay">
///     How long to wait before that. Without one the wait grows with each delivery. A transport has a longest delay, and waits no longer than that.
/// </param>
[PublicAPI]
public sealed record Retry(TimeSpan? Delay = null)
{
    /// <summary>
    ///     Why the event could not be handled, which is logged and kept with the message.
    /// </summary>
    public string? Reason { get; init; }
}

/// <summary>
///     The event can never be handled. The message goes to the dead-letter queue at once.
/// </summary>
/// <param name="Reason">Why, in a few words. It is kept with the message; LaunchPad's own reasons are <see cref="RejectReasons" />.</param>
[PublicAPI]
public sealed record Reject(string Reason)
{
    /// <summary>
    ///     What else there is to say about it, which is kept with the message too.
    /// </summary>
    public string? Description { get; init; }
}

/// <summary>
///     The reasons LaunchPad itself rejects a received event for.
/// </summary>
[PublicAPI]
public static class RejectReasons
{
    /// <summary>The body of the message is not the event as JSON.</summary>
    public const string Unreadable = "Unreadable";

    /// <summary>The message carries another event than the one the subscription is for, or doesn't say which.</summary>
    public const string UnknownEvent = "UnknownEvent";

    /// <summary>The event doesn't meet the rules of its validator.</summary>
    public const string Invalid = "Invalid";

    /// <summary>
    ///     A request the handler sent was refused, as its caller may not send it, or the event itself was. The handler let the
    ///     <see cref="Foundation.NotAuthenticatedException" /> or <see cref="Foundation.NotAuthorizedException" /> through.
    /// </summary>
    public const string Refused = "Refused";
}
