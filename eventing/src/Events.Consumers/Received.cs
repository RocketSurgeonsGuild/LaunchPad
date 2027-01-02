using Keryx;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts
///     list with <c>[Receives&lt;TEvent&gt;]</c>, beside the event's one handler, which answers an <see cref="Outcome" />.
/// </summary>
/// <remarks>
///     <para>The derived type takes the event and nothing else. LaunchPad makes one for each delivery and sets what the message says about it.</para>
///     <para>
///         LaunchPad delivers one, and validates nothing of it: the event is its producer's, and a handler that can't use one answers
///         <see cref="Reject" />. With <c>Rocket.Surgery.LaunchPad.Authorization</c> it needs no access rule, whoever sends it, so never make one of
///         what a caller sent. A test hands an event to its handler with <see cref="EventReceiver.Create" />.
///     </para>
/// </remarks>
/// <example>
///     <code>
///     public static partial class OnPaymentSettled
///     {
///         public sealed record Message(PaymentSettled Event) : Received&lt;PaymentSettled&gt;(Event);
///
///         private static async ValueTask&lt;Outcome&gt; Handle(Message message, Orders orders, CancellationToken cancellationToken)
///         {
///             await orders.Settle(message.Event.OrderId, cancellationToken);
///             return new Done();
///         }
///     }
///     </code>
/// </example>
/// <param name="Event">The event.</param>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
public abstract record Received<TEvent>(TEvent Event) : IRequest<Outcome>, IReceivedEvent, IDeliveredRequest
    where TEvent : notnull
{
    /// <inheritdoc />
    public string Id { get; init; } = "";

    /// <inheritdoc />
    public string? Source { get; init; }

    /// <inheritdoc />
    public string? Subscription { get; init; }

    /// <inheritdoc />
    public DateTimeOffset? Time { get; init; }

    /// <inheritdoc />
    public int DeliveryCount { get; init; } = 1;
}
