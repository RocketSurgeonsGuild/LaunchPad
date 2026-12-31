namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     How one event is published. There are no settings yet: the parameter is there so that a later version can add some, such as a session or a
///     delay, without changing <see cref="IEventPublisher" />, which applications implement and mock.
/// </summary>
/// <remarks>
///     Every outbox, and every transport that pushes to connected clients, gets the object the application passed, as
///     <see cref="PublishedEvent{TEvent}.Options" />. A push can still read it after the publish, so don't change it then. One object can be used
///     for many events.
/// </remarks>
[PublicAPI]
public sealed class EventPublishOptions;
