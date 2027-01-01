namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Pushes events to the clients that are connected now: types marked <c>[Event]</c>, over every event host for server-sent events or SignalR
///     that lists the event with <c>[Sends&lt;T&gt;]</c>.
/// </summary>
/// <remarks>
///     <para>
///         An event goes out at once, whatever transaction is open, and can't be taken back: push it after the changes it is about are saved. It
///         is kept nowhere, so a client that isn't connected doesn't get it.
///     </para>
///     <para>
///         It has nothing to do with <see cref="IEventPublisher" />, which keeps an event with the application's changes for the event hosts over a
///         broker. An event for both is published and pushed.
///     </para>
///     <para>The pusher is a singleton, so a background service can have it too.</para>
/// </remarks>
[PublicAPI]
public interface IEventPusher
{
    /// <summary>
    ///     Pushes an event to the clients of every event host that lists <typeparamref name="TEvent" />. An event no such host lists goes nowhere.
    /// </summary>
    /// <remarks>
    ///     The type argument decides which hosts get the event, not the type of the value: the <c>Landed</c> case of a listed union <c>Outcome</c>
    ///     is pushed with <c>PushAsync&lt;Outcome&gt;(new Landed(…))</c>.
    /// </remarks>
    /// <typeparam name="TEvent">The event's type, as the event hosts list it.</typeparam>
    /// <param name="event">The event.</param>
    /// <param name="cancellationToken">
    ///     Stops the push. A request's token is cancelled when its caller disconnects, and the event would then be lost to every client, so leave it
    ///     out for what has happened already.
    /// </param>
    /// <returns>A task that completes when the event is on its way to the clients, not when they have received it.</returns>
    /// <exception cref="AggregateException">
    ///     Several hosts could not push the event. One host's exception is thrown as it is. The clients of the other hosts still got it.
    /// </exception>
    ValueTask PushAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IEvent;
}
