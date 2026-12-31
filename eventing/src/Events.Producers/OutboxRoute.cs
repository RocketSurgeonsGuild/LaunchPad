namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Which event of which event host a message is.
/// </summary>
/// <param name="EventHost">The full name of the event host.</param>
/// <param name="EventName">The event's name on the wire.</param>
[PublicAPI]
public readonly record struct OutboxRoute(string EventHost, string EventName);

/// <summary>What sends one event of one event host that is kept in an outbox.</summary>
internal sealed record OutboxRegistration(string Outbox, OutboxRoute Route, Func<IServiceProvider, IEventSender> Sender);

/// <summary>Says that the application has an outbox of this name.</summary>
internal sealed record OutboxName(string Name);
