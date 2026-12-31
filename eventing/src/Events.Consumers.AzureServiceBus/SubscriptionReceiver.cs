using System.Collections.Concurrent;
using System.Diagnostics;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     Receives the events of every subscription for as long as the application runs. The <see cref="EventDeliveryHandler" /> handles each.
/// </summary>
/// <remarks>
///     <para>
///         It starts after the application's other hosted services, so a handler finds an application that has started. When the application
///         stops it takes nothing new and waits for the handlers that run, for as long as the host's shutdown timeout allows. It doesn't start
///         at all where something else receives (<see cref="IEventSubscriptionTriggers" />).
///     </para>
///     <para>
///         An event that waits for its next delivery leaves the client's callback, so that the client takes another one in its place, and its
///         lock is renewed here. Changing how many the client takes at a time instead would not do: to take fewer again it cancels handlers
///         that run, whichever they are.
///     </para>
/// </remarks>
internal sealed partial class SubscriptionReceiver(
    IOptions<AzureServiceBusOptions> options,
    IEnumerable<EventSubscription> subscriptions,
    IEnumerable<IEventSubscriptionTriggers> triggers,
    EventDeliveryHandler handler,
    IServiceProvider services,
    TimeProvider timeProvider,
    ILogger<SubscriptionReceiver> logger
) : IHostedLifecycleService, IAsyncDisposable
{
    // How long the lock is renewed past the longest handling and delay together, to settle the message in.
    private static readonly TimeSpan _settling = TimeSpan.FromMinutes(1);

    // What handlers that were cancelled get to give their messages back in, once the host waits no longer.
    private static readonly TimeSpan _givingUp = TimeSpan.FromSeconds(2);

    private readonly List<ServiceBusProcessor> _processors = [];
    private readonly CancellationTokenSource _stopping = new();
    private readonly CancellationTokenSource _abort = new();
    private readonly ConcurrentDictionary<Task, byte> _waiting = [];
    private ServiceBusClient? _client;
    private Task _stopped = Task.CompletedTask;

    public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // What can't work at all stops the application here, before it is told that it has started.
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Receive || triggers.Any() || DocumentBuild.IsRunning) return Task.CompletedTask;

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
            // This receiver renews the locks of what waits, and receives nothing.
            var places = settings.CountWaitingEvents ? null : new WaitingPlaces(settings.MaxWaitingEvents, _client.CreateReceiver(subscription.Topic, subscription.Name));
            processor.ProcessMessageAsync += args => HandleAsync(subscription, receiver, args, places);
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
        _stopped = StopReceivingAsync();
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

    private async Task StopReceivingAsync()
    {
        await Task.WhenAll([.. _processors.Select(processor => processor.StopProcessingAsync(CancellationToken.None))]).ConfigureAwait(false);
        // No handler runs now, so nothing begins to wait any more.
        await Task.WhenAll(_waiting.Keys).ConfigureAwait(false);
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

    internal async Task HandleAsync(EventSubscription subscription, IEventReceiver receiver, ProcessMessageEventArgs args, WaitingPlaces? places = null)
    {
        // Neither is disposed with the delivery, as the client can still say that the lock is lost while this returns.
        var (lost, settled) = (new CancellationTokenSource(), new CancellationTokenSource());
        Task OnLost(MessageLockLostEventArgs lockLost) => LostAsync(lockLost, lost, settled.Token);
        args.MessageLockLostAsync += OnLost;
        try
        {
            var delivery = new Delivery(args, lost.Token, _stopping.Token, _abort.Token);
            if (await handler.HandleOnceAsync(subscription, receiver, delivery).ConfigureAwait(false) is not { } waiting) return;
            if (waiting.Delay > TimeSpan.Zero && !lost.IsCancellationRequested && !_stopping.IsCancellationRequested && places?.TryTake() is true)
            {
                Track(WaitAsync(subscription, args, waiting, places));
                return;
            }

            await handler.GiveBackAsync(subscription, delivery, waiting).ConfigureAwait(false);
        }
        finally
        {
            args.MessageLockLostAsync -= OnLost;
            await settled.CancelAsync().ConfigureAwait(false);
        }
    }

    // The client renews the lock no longer than its callback runs, so this begins to before that returns.
    private async Task WaitAsync(EventSubscription subscription, ProcessMessageEventArgs args, WaitingEvent waiting, WaitingPlaces places)
    {
        try
        {
            var held = new MessageLock(args.Message.LockedUntil, RenewAsync, waiting.Delay + _settling, timeProvider, OnLost);
            await using var _ = held.ConfigureAwait(false);
            await handler.GiveBackAsync(subscription, new Delivery(args, held.Lost, _stopping.Token, _abort.Token), waiting).ConfigureAwait(false);
        }
        finally
        {
            places.Release();
        }

        async Task<DateTimeOffset?> RenewAsync(CancellationToken cancellationToken)
        {
            await places.Locks.RenewMessageLockAsync(args.Message, cancellationToken).ConfigureAwait(false);
            return args.Message.LockedUntil;
        }

        void OnLost(Exception? exception) => LogWaitLost(exception, subscription.Topic, waiting.Id);
    }

    private void Track(Task waiting)
    {
        _waiting[waiting] = 0;
        _ = waiting.ContinueWith(static (task, all) => ( (ConcurrentDictionary<Task, byte>)all! ).TryRemove(task, out _), _waiting, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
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

    [LoggerMessage(LogLevel.Error, "{EventName} can't be received from the subscription {Subscription}; it is tried again")]
    private partial void LogReceiveFailed(Exception exception, string eventName, string subscription);

    [LoggerMessage(LogLevel.Warning, "The lock of a {EventName} from the subscription {Subscription} could not be renewed; the event may be delivered again before its handler is done")]
    private partial void LogRenewFailed(Exception exception, string eventName, string subscription);

    [LoggerMessage(LogLevel.Warning, "The lock of {EventName} ({CloudEventId}), which waits for its next delivery, could not be renewed; the broker may deliver it before the wait is over")]
    private partial void LogWaitLost(Exception? exception, string eventName, string cloudEventId);

    [LoggerMessage(LogLevel.Warning, "The application stopped while handlers of received events were still running; the broker delivers their events again")]
    private partial void LogHandlersLeft();

    private sealed class Delivery(ProcessMessageEventArgs args, CancellationToken lost, CancellationToken stopping, CancellationToken abort) : EventDelivery(args.Message)
    {
        public override CancellationToken Lost => lost;

        public override CancellationToken Stopping => stopping;

        public override CancellationToken Abort => abort;

        public override Task CompleteAsync() => args.CompleteMessageAsync(Message, CancellationToken.None);

        public override Task DeadLetterAsync(string reason, string? description) => args.DeadLetterMessageAsync(Message, reason, description, CancellationToken.None);

        public override Task AbandonAsync(Dictionary<string, object>? properties) => args.AbandonMessageAsync(Message, properties, CancellationToken.None);
    }
}
