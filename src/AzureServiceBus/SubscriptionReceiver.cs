using System.Diagnostics;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     Receives the events of every subscription for as long as the application runs, and settles each message as its handler's outcome says.
/// </summary>
/// <remarks>
///     <para>
///         It starts after the application's other hosted services, so a handler finds an application that has started. When the application
///         stops it takes nothing new and waits for the handlers that run, for as long as the host's shutdown timeout allows.
///     </para>
///     <para>
///         Azure Service Bus has no delay between two deliveries, and an application may not schedule a copy for one subscription alone. So a
///         message that is to be delivered again stays locked to this instance until the delay is over, and is given back then. An instance that is
///         killed loses the lock, and the broker delivers the message again when it ends.
///     </para>
/// </remarks>
internal sealed partial class SubscriptionReceiver(
    IOptions<AzureServiceBusOptions> options,
    IEnumerable<Subscription> subscriptions,
    IServiceProvider services,
    TimeProvider timeProvider,
    ILogger<SubscriptionReceiver> logger
) : IHostedLifecycleService, IAsyncDisposable
{
    /// <summary>The property of a message that says why its last delivery failed, which the dead-letter queue keeps.</summary>
    internal const string RetryReason = "launchpad_retryReason";

    // What a message may keep of a reason: the client takes 4096 characters.
    private const int MaxReason = 4096;

    // How long the lock is renewed past the longest handling and delay together, to settle the message in.
    private static readonly TimeSpan _settling = TimeSpan.FromMinutes(1);

    // What handlers that were cancelled get to give their messages back in, once the host waits no longer.
    private static readonly TimeSpan _givingUp = TimeSpan.FromSeconds(2);

    private readonly List<ServiceBusProcessor> _processors = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly CancellationTokenSource _abort = new();
    private ServiceBusClient? _client;
    private Task _stopped = Task.CompletedTask;

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // What can't work at all stops the application here, before it is told that it has started.
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Receive || BuildTime.WritesDocuments) return Task.CompletedTask;

        var receivers = subscriptions.Select(subscription => (Subscription: subscription, Receiver: subscription.Receiver(services))).ToArray();
        var clientOptions = new ServiceBusClientOptions();
        settings.ConfigureClient?.Invoke(clientOptions);
        _client = AzureServiceBusConnection.CreateClient(settings, clientOptions);
        foreach (var (subscription, receiver) in receivers)
        {
            var processor = _client.CreateProcessor(
                subscription.Topic,
                subscription.Name,
                new()
                {
                    AutoCompleteMessages = false,
                    MaxConcurrentCalls = settings.MaxConcurrentEvents,
                    MaxAutoLockRenewalDuration = settings.MaxHandlingTime + settings.MaxRetryDelay + _settling,
                }
            );
            processor.ProcessMessageAsync += args => HandleAsync(subscription, receiver, args);
            processor.ProcessErrorAsync += args =>
            {
                if (args.CancellationToken.IsCancellationRequested) return Task.CompletedTask;
                if (args.ErrorSource is ServiceBusErrorSource.RenewLock) LogRenewFailed(args.Exception, subscription.Topic, subscription.Name);
                else LogReceiveFailed(args.Exception, subscription.Topic, subscription.Name);
                return Task.CompletedTask;
            };
            _processors.Add(processor);
        }

        return Task.CompletedTask;
    }

    public async Task StartedAsync(CancellationToken cancellationToken)
    {
        // Whatever starts the application may be traced, and is no part of the events that come later.
        Activity.Current = null;
        foreach (var processor in _processors) await processor.StartProcessingAsync(cancellationToken).ConfigureAwait(false);
    }

    // As early as there is a way to, so that no event comes while the application stops. StopAsync waits for the handlers that run; hosted
    // services that were registered after this one stop before it, as they do for every other.
    public async Task StoppingAsync(CancellationToken cancellationToken)
    {
        // In this order, so that an event that is given back doesn't come to this instance again.
        _stopped = Task.WhenAll([.. _processors.Select(processor => processor.StopProcessingAsync(CancellationToken.None))]);
        // The events that wait for their next delivery are given back at once.
        await _stopping.CancelAsync().ConfigureAwait(false);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _stopped.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await _abort.CancelAsync().ConfigureAwait(false);
            await _stopped.WaitAsync(_givingUp, CancellationToken.None).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (!_stopped.IsCompleted) LogHandlersLeft();
        }
    }

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // Not the processors, which would wait for a handler that doesn't end.
    public async ValueTask DisposeAsync()
    {
        // Nothing stopped it when the application failed to start after this did.
        await _stopping.CancelAsync().ConfigureAwait(false);
        await _abort.CancelAsync().ConfigureAwait(false);
        if (_client is { }) await _client.DisposeAsync().ConfigureAwait(false);
    }

    internal async Task HandleAsync(Subscription subscription, IEventReceiver receiver, ProcessMessageEventArgs args)
    {
        // Neither is disposed with the delivery, as the client can still say that the lock is lost while this returns.
        var (lost, settled) = (new CancellationTokenSource(), new CancellationTokenSource());
        Task OnLost(MessageLockLostEventArgs lockLost) => LostAsync(lockLost, lost, settled.Token);
        args.MessageLockLostAsync += OnLost;
        try
        {
            var incoming = EventMessage.Read(args.Message);
            var outcome = await ProcessAsync(subscription, receiver, args, incoming, lost.Token).ConfigureAwait(false);
            if (outcome.Value is Retry retry) await GiveBackAsync(subscription, args, incoming, retry, lost.Token).ConfigureAwait(false);
        }
        finally
        {
            args.MessageLockLostAsync -= OnLost;
            await settled.CancelAsync().ConfigureAwait(false);
        }
    }

    // The client says that the lock is lost, once, after any renewal that failed. It goes on renewing when the failure may pass, and until the
    // lock's end nobody else gets the event, so a handler isn't stopped for a connection that was away for a moment.
    private async Task LostAsync(MessageLockLostEventArgs lockLost, CancellationTokenSource lost, CancellationToken settled)
    {
        while (lockLost.Exception is ServiceBusException { IsTransient: true } && lockLost.Message.LockedUntil - timeProvider.GetUtcNow() is { Ticks: > 0 } left)
        {
            await Task.Delay(left, timeProvider, settled).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (settled.IsCancellationRequested) return;
        }

        await lost.CancelAsync().ConfigureAwait(false);
    }

    // The span of the delivery: the handler, and taking the message off the subscription, but not the wait before the next delivery.
    private async Task<Outcome> ProcessAsync(Subscription subscription, IEventReceiver receiver, ProcessMessageEventArgs args, IncomingEvent incoming, CancellationToken lost)
    {
        using var span = EventsInstrumentation.StartProcess("servicebus", subscription.Topic, subscription.Name, subscription.Topic, incoming);
        var outcome = await ReceiveAsync(subscription, receiver, incoming, span, lost).ConfigureAwait(false);
        EventsInstrumentation.SetOutcome(span, outcome);
        try
        {
            // Not cancelled when the application stops: what is handled should not be delivered again.
            switch (outcome.Value)
            {
                case Done:
                    await args.CompleteMessageAsync(args.Message, CancellationToken.None).ConfigureAwait(false);
                    break;
                case Reject reject:
                    LogRejected(subscription.Topic, incoming.Id, reject.Reason, reject.Description);
                    await args.DeadLetterMessageAsync(args.Message, Shortened(reject.Reason), Shortened(reject.Description), CancellationToken.None).ConfigureAwait(false);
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

    private async Task<Outcome> ReceiveAsync(Subscription subscription, IEventReceiver receiver, IncomingEvent incoming, Activity span, CancellationToken lost)
    {
        using var handling = CancellationTokenSource.CreateLinkedTokenSource(lost, _abort.Token);
        handling.CancelAfter(options.Value.MaxHandlingTime);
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
            if (_abort.IsCancellationRequested) LogStopped(subscription.Topic, incoming.Id);
            else LogFailed(e, subscription.Topic, incoming.Id, incoming.DeliveryCount);
            return new Retry { Reason = $"{e.GetType().FullName}: {e.Message}" };
        }
    }

    private async Task GiveBackAsync(Subscription subscription, ProcessMessageEventArgs args, IncomingEvent incoming, Retry retry, CancellationToken lost)
    {
        using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(lost, _stopping.Token))
        {
            await Task.Delay(options.Value.DelayAfter(incoming.DeliveryCount, retry.Delay), timeProvider, waiting.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        // Then the broker delivers it again by itself.
        if (lost.IsCancellationRequested) return;
        try
        {
            var reason = Shortened(retry.Reason);
            await args.AbandonMessageAsync(args.Message, reason is { } ? new Dictionary<string, object> { [RetryReason] = reason } : null, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            LogNotSettled(e, subscription.Topic, incoming.Id, nameof(Retry));
        }
    }

    private static string? Shortened(string? text) => text is { Length: > MaxReason } ? text[..MaxReason] : text;

    [LoggerMessage(LogLevel.Error, "{EventName} can't be received from the subscription {Subscription}; it is tried again")]
    private partial void LogReceiveFailed(Exception exception, string eventName, string subscription);

    [LoggerMessage(LogLevel.Warning, "The lock of a {EventName} from the subscription {Subscription} could not be renewed; the event may be delivered again before its handler is done")]
    private partial void LogRenewFailed(Exception exception, string eventName, string subscription);

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({EventId}) was cancelled, as the application stops; the event is delivered again")]
    private partial void LogStopped(string eventName, string eventId);

    [LoggerMessage(LogLevel.Error, "{EventName} ({EventId}) could not be handled at delivery {DeliveryCount}; it is delivered again after a delay")]
    private partial void LogFailed(Exception exception, string eventName, string eventId, int deliveryCount);

    [LoggerMessage(LogLevel.Warning, "The handler of {EventName} ({EventId}) asked for another delivery at delivery {DeliveryCount}: {Reason}")]
    private partial void LogRetry(string eventName, string eventId, int deliveryCount, string? reason);

    [LoggerMessage(LogLevel.Error, "{EventName} ({EventId}) is rejected and goes to the dead-letter queue: {Reason} {Description}")]
    private partial void LogRejected(string eventName, string eventId, string reason, string? description);

    [LoggerMessage(LogLevel.Warning, "{EventName} ({EventId}) is handled, but the broker could not be told that the outcome is {Outcome}; it delivers the event again")]
    private partial void LogNotSettled(Exception exception, string eventName, string eventId, string outcome);

    [LoggerMessage(LogLevel.Warning, "The application stopped while handlers of received events were still running; the broker delivers their events again")]
    private partial void LogHandlersLeft();
}
