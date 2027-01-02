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

    // How long a handler that was cancelled gets to end, before the log says that it doesn't.
    private static readonly TimeSpan _ending = TimeSpan.FromSeconds(5);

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

        if (await HandleOnceAsync(subscription, receiver, delivery).ConfigureAwait(false) is { } waiting) await GiveBackAsync(subscription, delivery, waiting).ConfigureAwait(false);
    }

    /// <summary>
    ///     Handles one delivery, up to the wait before the next one. It never throws, as <see cref="HandleAsync" />.
    /// </summary>
    /// <returns>What <see cref="GiveBackAsync" /> takes, or null when the message is settled or can't be any more.</returns>
    internal async Task<WaitingEvent?> HandleOnceAsync(EventSubscription subscription, IEventReceiver receiver, EventDelivery delivery)
    {
        var started = timeProvider.GetTimestamp();
        var incoming = ReceivedMessage.Read(delivery.Message);
        var outcome = await ProcessAsync(subscription, receiver, delivery, incoming).ConfigureAwait(false);
        if (outcome.Value is not Retry retry) return null;

        var delay = options.Value.DelayAfter(incoming.DeliveryCount, retry.Delay);
        if (delivery.MaxDuration - timeProvider.GetElapsedTime(started) is { } left && left < delay) delay = left > TimeSpan.Zero ? left : TimeSpan.Zero;
        return new(incoming.Id, delay, Shortened(retry.Reason));
    }

    // The span of the delivery: the handler, and taking the message off the subscription, but not the wait before the next delivery.
    private async Task<Outcome> ProcessAsync(EventSubscription subscription, IEventReceiver receiver, EventDelivery delivery, IncomingEvent incoming)
    {
        using var span = ReceivingInstrumentation.StartProcess("servicebus", subscription.Topic, subscription.Name, subscription.Topic, incoming);
        var outcome = await ReceiveAsync(subscription, receiver, delivery, incoming, span).ConfigureAwait(false);
        ReceivingInstrumentation.SetOutcome(span, outcome);
        ReceivingInstrumentation.RecordDelivery(subscription.EventHost, subscription.Topic, subscription.Name, outcome);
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
                    await delivery.DeadLetterAsync(Shortened(reject.Reason), Shortened(reject.Description)).ConfigureAwait(false);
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
        var limit = delivery.MaxDuration is { } most && most < options.Value.MaxHandlingTime ? most : options.Value.MaxHandlingTime;
        using var time = new CancellationTokenSource(limit, timeProvider);
        using var handling = CancellationTokenSource.CreateLinkedTokenSource(time.Token, delivery.Lost);
        // Whether it is the application's stop that cancels the handler, and not its time or its lock, which may be over before or after that.
        var isStopped = false;
        using var stop = delivery.Abort.Register(
            () =>
            {
                isStopped = !handling.IsCancellationRequested;
                handling.Cancel();
            }
        );
        // One that never ends takes the place of another event for good, and nothing else would say so.
        var goesOn = timeProvider.CreateTimer(_ => LogGoesOn(subscription.Topic, incoming.Id, limit), null, limit + _ending, Timeout.InfiniteTimeSpan);
        await using var _ = goesOn.ConfigureAwait(false);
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
            // An HttpClient whose own timeout is over says that it was cancelled too.
            if (isStopped && e is OperationCanceledException { InnerException: not TimeoutException }) LogStopped(subscription.Topic, incoming.Id);
            else if (delivery.Abort.IsCancellationRequested) LogFailedAtStop(e, subscription.Topic, incoming.Id, incoming.DeliveryCount);
            else LogFailed(e, subscription.Topic, incoming.Id, incoming.DeliveryCount);
            // Not its text, which can have anything in it: whoever can read the queue isn't always who can read the log.
            return new Retry { Reason = e.GetType().FullName };
        }
    }

    /// <summary>Waits, and gives the message back to the broker, which delivers it again. It never throws.</summary>
    internal async Task GiveBackAsync(EventSubscription subscription, EventDelivery delivery, WaitingEvent waiting)
    {
        using (var ending = CancellationTokenSource.CreateLinkedTokenSource(delivery.Lost, delivery.Stopping))
        {
            await Task.Delay(waiting.Delay, timeProvider, ending.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        // Then the broker delivers it again by itself.
        if (delivery.Lost.IsCancellationRequested) return;
        try
        {
            await delivery.AbandonAsync(waiting.Reason is { } reason ? new() { [RetryReason] = reason } : null).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            LogNotSettled(e, subscription.Topic, waiting.Id, nameof(Retry));
        }
    }

    [return: NotNullIfNotNull(nameof(text))]
    private static string? Shortened(string? text) => text is { Length: > MaxReason } ? text[..MaxReason] : text;

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({CloudEventId}) was cancelled, as the application stops; the event is delivered again")]
    private partial void LogStopped(string eventName, string cloudEventId);

    [LoggerMessage(LogLevel.Error, "The handler of {EventName} ({CloudEventId}) goes on although its time of {MaxHandlingTime} is over and its cancellation token is cancelled; it takes the place of another event, and this one may be delivered again before it ends")]
    private partial void LogGoesOn(string eventName, string cloudEventId, TimeSpan maxHandlingTime);

    [LoggerMessage(LogLevel.Error, "{EventName} ({CloudEventId}) could not be handled at delivery {DeliveryCount}; it is delivered again after a delay")]
    private partial void LogFailed(Exception exception, string eventName, string cloudEventId, int deliveryCount);

    // Only a warning: SqlClient, for one, says with an error of its own that a query was cancelled, and nothing here can tell that from another.
    [LoggerMessage(LogLevel.Warning, "{EventName} ({CloudEventId}) could not be handled at delivery {DeliveryCount}, while the application stops; the event is delivered again")]
    private partial void LogFailedAtStop(Exception exception, string eventName, string cloudEventId, int deliveryCount);

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({CloudEventId}) asked for another delivery at delivery {DeliveryCount}: {Reason}")]
    private partial void LogRetry(string eventName, string cloudEventId, int deliveryCount, string? reason);

    [LoggerMessage(LogLevel.Error, "{EventName} ({CloudEventId}) is rejected and goes to the dead-letter queue: {Reason} {Description}")]
    private partial void LogRejected(string eventName, string cloudEventId, string reason, string? description);

    [LoggerMessage(LogLevel.Warning, "{EventName} ({CloudEventId}) is handled, but the broker could not be told that the outcome is {Outcome}; it delivers the event again")]
    private partial void LogNotSettled(Exception exception, string eventName, string cloudEventId, string outcome);
}

/// <summary>An event that waits for its next delivery.</summary>
/// <param name="Id">The event's ID.</param>
/// <param name="Delay">How long it waits.</param>
/// <param name="Reason">Why it is delivered again, for its message.</param>
internal sealed record WaitingEvent(string Id, TimeSpan Delay, string? Reason);
