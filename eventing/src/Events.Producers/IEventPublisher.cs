namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Publishes events to other services: types marked <c>[Event]</c> that say something happened. One publish sends the event over every event
///     host over a broker (Azure Service Bus) that lists it with <c>[Sends&lt;T&gt;]</c>.
/// </summary>
/// <remarks>
///     <para>The publisher is a scoped service. A singleton, such as a background service, creates a scope to publish.</para>
///     <para>
///         The event is kept with the changes of the event host's <c>DbContext</c>: publish before <c>SaveChangesAsync</c>, which saves both. The
///         event is sent once they are committed, and never when they are rolled back.
///     </para>
///     <para>Clients connected over server-sent events or SignalR get what is pushed with <see cref="IEventPusher" />, and not what is published.</para>
/// </remarks>
[PublicAPI]
public interface IEventPublisher
{
    /// <summary>
    ///     Publishes an event to every event host over a broker that lists <typeparamref name="TEvent" />. An event no such host lists goes nowhere.
    /// </summary>
    /// <remarks>
    ///     The type argument decides which hosts get the event, not the type of the value: the <c>Landed</c> case of a listed union <c>Outcome</c>
    ///     is published with <c>PublishAsync&lt;Outcome&gt;(new Landed(…))</c>.
    /// </remarks>
    /// <typeparam name="TEvent">The event's type, as the event hosts list it.</typeparam>
    /// <param name="event">The event.</param>
    /// <param name="options">How this one event is published, or null for the defaults. There is nothing to set yet.</param>
    /// <param name="cancellationToken">Stops publishing: the hosts that have not taken the event yet don't get it.</param>
    /// <returns>A task that completes when every host has taken the event, which is sent once the changes are committed.</returns>
    /// <exception cref="AggregateException">
    ///     Several hosts could not take the event. One host's exception is thrown as it is. The other hosts still got it.
    /// </exception>
    ValueTask PublishAsync<TEvent>(TEvent @event, EventPublishOptions? options = null, CancellationToken cancellationToken = default)
        where TEvent : IEvent;
}
