namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Publishes events: plain types that say something happened. One publish sends the event over every event host that lists it with
///     <c>[Sends&lt;T&gt;]</c>.
/// </summary>
/// <remarks>
///     <para>The publisher is a scoped service. A singleton, such as a background service, creates a scope to publish.</para>
///     <para>
///         An event host over a broker (Azure Service Bus) keeps the event with the changes of its <c>DbContext</c>: publish before
///         <c>SaveChangesAsync</c>, which saves both. The event is sent once they are committed, and never when they are rolled back.
///     </para>
///     <para>
///         An event host over a client transport (server-sent events, SignalR) pushes the event to the clients that are connected. When a broker's
///         host lists the event too, that is once those changes are committed, and never when they are rolled back. Otherwise it is after the
///         commit of the transaction that is open on a <c>DbContext</c> with an outbox, and at once when there is none. A push is not kept
///         anywhere: it is lost if the process dies right after the commit.
///     </para>
/// </remarks>
[PublicAPI]
public interface IEventPublisher
{
    /// <summary>
    ///     Publishes an event to every event host that lists <typeparamref name="TEvent" />. An event no host lists goes nowhere.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The type argument decides which hosts get the event, not the type of the value: the <c>Landed</c> case of a listed union
    ///         <c>Outcome</c> is published with <c>PublishAsync&lt;Outcome&gt;(new Landed(…))</c>.
    ///     </para>
    ///     <para>
    ///         Once what happened is saved, publish it without a cancellation token: a request's is cancelled when its caller disconnects, and the
    ///         event would then be lost to every client.
    ///     </para>
    /// </remarks>
    /// <typeparam name="TEvent">The event's type, as the event hosts list it.</typeparam>
    /// <param name="event">The event.</param>
    /// <param name="options">How this one event is published, or null for the defaults. There is nothing to set yet.</param>
    /// <param name="cancellationToken">Stops publishing: the hosts that have not taken the event yet don't get it.</param>
    /// <returns>A task that completes when every host has taken the event or waits for the commit, not when its clients have received it.</returns>
    /// <exception cref="AggregateException">
    ///     Several hosts could not take the event. One host's exception is thrown as it is. The other hosts still got it, but nothing is
    ///     pushed to clients when the outbox could not keep it. A push that fails after a commit is logged instead.
    /// </exception>
    /// <exception cref="TimeoutException">
    ///     An event host did not push the event to its clients in time, outside of a transaction.
    /// </exception>
    ValueTask PublishAsync<TEvent>(TEvent @event, EventPublishOptions? options = null, CancellationToken cancellationToken = default)
        where TEvent : notnull;
}
