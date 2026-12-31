using System.ComponentModel;

using Azure.Messaging.ServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     One delivery of a message: how it is settled, and what ends it early. Each way there is to receive has its own.
/// </summary>
/// <param name="message">The message.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class EventDelivery(ServiceBusReceivedMessage message)
{
    /// <summary>
    ///     The message.
    /// </summary>
    public ServiceBusReceivedMessage Message { get; } = message ?? throw new ArgumentNullException(nameof(message));

    /// <summary>
    ///     The ID of the event in it, which can be another one than the message's.
    /// </summary>
    public string EventId => ReceivedMessage.Id(Message);

    /// <summary>
    ///     How long the delivery may take in all, the wait before the next one included, or <see langword="null" /> for no limit but the options'.
    /// </summary>
    public virtual TimeSpan? MaxDuration => null;

    /// <summary>
    ///     Cancelled when the message isn't locked to this instance any more, so its handler stops and there is nothing to settle.
    /// </summary>
    public abstract CancellationToken Lost { get; }

    /// <summary>
    ///     Cancelled when nothing should wait for its next delivery any longer.
    /// </summary>
    public abstract CancellationToken Stopping { get; }

    /// <summary>
    ///     Cancelled when the handlers have to stop, as the application does.
    /// </summary>
    public abstract CancellationToken Abort { get; }

    /// <summary>
    ///     Takes the message off the subscription.
    /// </summary>
    /// <returns>A task that completes when the broker has confirmed it.</returns>
    public abstract Task CompleteAsync();

    /// <summary>
    ///     Moves the message to the dead-letter queue.
    /// </summary>
    /// <param name="reason">Why.</param>
    /// <param name="description">Why, in more words.</param>
    /// <returns>A task that completes when the broker has confirmed it.</returns>
    public abstract Task DeadLetterAsync(string reason, string? description);

    /// <summary>
    ///     Gives the message back, which the broker then delivers again.
    /// </summary>
    /// <param name="properties">Properties the message gets, if any.</param>
    /// <returns>A task that completes when the broker has confirmed it.</returns>
    public abstract Task AbandonAsync(Dictionary<string, object>? properties);
}
