using System.ComponentModel;
using System.Diagnostics;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     Handles one delivery of an event and settles its message as the handler's outcome says, whoever received it.
/// </summary>
/// <remarks>
///     Azure Service Bus has no delay between two deliveries, and an application may not schedule a copy for one subscription alone. So a
///     message that is to be delivered again stays locked to this instance until the delay is over, and is given back then. An instance that is
///     killed loses the lock, and the broker delivers the message again when it ends.
/// </remarks>
/// <param name="options">How long a handler may take, and how long a retry waits.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="logger">The logger.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed partial class EventDeliveryHandler(IOptions<AzureServiceBusOptions> options, TimeProvider timeProvider, ILogger<EventDeliveryHandler> logger)
{
    /// <summary>The property of a message that says why its last delivery failed, which the dead-letter queue keeps.</summary>
    internal const string RetryReason = "launchpad_retryReason";

    // What a message may keep of a reason: the client takes 4096 characters.
    private const int MaxReason = 4096;

    /// <summary>
    ///     Handles one delivery. It never throws for a handler that failed or a message that could not be settled: the event is delivered again.
    /// </summary>
    /// <param name="subscription">What the message was received from.</param>
    /// <param name="receiver">What handles the event.</param>
    /// <param name="delivery">The delivery.</param>
    /// <returns>A task that completes when the message is settled, or can't be any more.</returns>
    public async Task HandleAsync(EventSubscription subscription, IEventReceiver receiver, EventDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        ArgumentNullException.ThrowIfNull(receiver);
        ArgumentNullException.ThrowIfNull(delivery);

        var started = timeProvider.GetTimestamp();
        var incoming = ReceivedMessage.Read(delivery.Message);
        var outcome = await ProcessAsync(subscription, receiver, delivery, incoming).ConfigureAwait(false);
        if (outcome.Value is Retry retry) await GiveBackAsync(subscription, delivery, incoming, retry, started).ConfigureAwait(false);
    }

    // The span of the delivery: the handler, and taking the message off the subscription, but not the wait before the next delivery.
    private async Task<Outcome> ProcessAsync(EventSubscription subscription, IEventReceiver receiver, EventDelivery delivery, IncomingEvent incoming)
    {
        using var span = ReceivingInstrumentation.StartProcess("servicebus", subscription.Topic, subscription.Name, subscription.Topic, incoming);
        var outcome = await ReceiveAsync(subscription, receiver, delivery, incoming, span).ConfigureAwait(false);
        ReceivingInstrumentation.SetOutcome(span, outcome);
        try
        {
            // Not cancelled when the application stops: what is handled should not be delivered again.
            switch (outcome.Value)
            {
                case Done:
                    await delivery.CompleteAsync().ConfigureAwait(false);
                    break;
                case Reject reject:
                    LogRejected(subscription.Topic, incoming.Id, reject.Reason, reject.Description);
                    await delivery.DeadLetterAsync(Shortened(reject.Reason)!, Shortened(reject.Description)).ConfigureAwait(false);
                    break;
                default:
                    break;
            }
        }
        // The broker delivers the message again when its lock ends, which it may have already.
        catch (Exception e)
        {
            EventsInstrumentation.Fail(span, e);
            LogNotSettled(e, subscription.Topic, incoming.Id, outcome.Value!.GetType().Name);
        }

        return outcome;
    }

    private async Task<Outcome> ReceiveAsync(EventSubscription subscription, IEventReceiver receiver, EventDelivery delivery, IncomingEvent incoming, Activity span)
    {
        using var handling = CancellationTokenSource.CreateLinkedTokenSource(delivery.Lost, delivery.Abort);
        handling.CancelAfter(delivery.MaxDuration is { } limit && limit < options.Value.MaxHandlingTime ? limit : options.Value.MaxHandlingTime);
        try
        {
            var outcome = await receiver.ReceiveAsync(incoming, handling.Token).ConfigureAwait(false);
            if (outcome.Value is null) throw new InvalidOperationException($"The handler of {subscription.Topic} answered no outcome.");
            if (outcome.Value is Retry retry) LogRetry(subscription.Topic, incoming.Id, incoming.DeliveryCount, retry.Reason);
            return outcome;
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(span, e);
            if (delivery.Abort.IsCancellationRequested) LogStopped(subscription.Topic, incoming.Id);
            else LogFailed(e, subscription.Topic, incoming.Id, incoming.DeliveryCount);
            return new Retry { Reason = $"{e.GetType().FullName}: {e.Message}" };
        }
    }

    private async Task GiveBackAsync(EventSubscription subscription, EventDelivery delivery, IncomingEvent incoming, Retry retry, long started)
    {
        var delay = options.Value.DelayAfter(incoming.DeliveryCount, retry.Delay);
        if (delivery.MaxDuration - timeProvider.GetElapsedTime(started) is { } left && left < delay) delay = left > TimeSpan.Zero ? left : TimeSpan.Zero;
        using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(delivery.Lost, delivery.Stopping))
        {
            await Task.Delay(delay, timeProvider, waiting.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        // Then the broker delivers it again by itself.
        if (delivery.Lost.IsCancellationRequested) return;
        try
        {
            var reason = Shortened(retry.Reason);
            await delivery.AbandonAsync(reason is { } ? new() { [RetryReason] = reason } : null).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            LogNotSettled(e, subscription.Topic, incoming.Id, nameof(Retry));
        }
    }

    private static string? Shortened(string? text) => text is { Length: > MaxReason } ? text[..MaxReason] : text;

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({CloudEventId}) was cancelled, as the application stops; the event is delivered again")]
    private partial void LogStopped(string eventName, string cloudEventId);

    [LoggerMessage(LogLevel.Error, "{EventName} ({CloudEventId}) could not be handled at delivery {DeliveryCount}; it is delivered again after a delay")]
    private partial void LogFailed(Exception exception, string eventName, string cloudEventId, int deliveryCount);

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({CloudEventId}) asked for another delivery at delivery {DeliveryCount}: {Reason}")]
    private partial void LogRetry(string eventName, string cloudEventId, int deliveryCount, string? reason);

    [LoggerMessage(LogLevel.Error, "{EventName} ({CloudEventId}) is rejected and goes to the dead-letter queue: {Reason} {Description}")]
    private partial void LogRejected(string eventName, string cloudEventId, string reason, string? description);

    [LoggerMessage(LogLevel.Warning, "{EventName} ({CloudEventId}) is handled, but the broker could not be told that the outcome is {Outcome}; it delivers the event again")]
    private partial void LogNotSettled(Exception exception, string eventName, string cloudEventId, string outcome);
}
