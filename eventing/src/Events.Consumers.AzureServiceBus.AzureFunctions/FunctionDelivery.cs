using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     A delivery the Azure Functions host received, which it also settles, and only for as long as the function runs.
/// </summary>
/// <remarks>
///     The host renews the lock for as long as <c>maxAutoLockRenewalDuration</c> says, which nothing in the application knows. So the lock is
///     renewed from here too, until the delivery is done, or a handler that never ends has had it for long enough. The host doesn't say when a renewed lock ends: it is as long as it was to begin with.
/// </remarks>
internal sealed partial class FunctionDelivery : EventDelivery, IAsyncDisposable
{
    private readonly ServiceBusMessageActions _actions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FunctionDelivery> _logger;
    private readonly CancellationToken _stopping;
    private readonly MessageLock _lock;
    // Shorter by what the application took to start.
    private TimeSpan? _maxDuration;
    private Exception? _error;
    private bool _settled;

    /// <summary>Starts to renew the lock.</summary>
    /// <param name="message">The message.</param>
    /// <param name="actions">Settles it.</param>
    /// <param name="maxDuration">How long the delivery may take in all, if there is a limit.</param>
    /// <param name="maxRenewal">How long the lock is renewed.</param>
    /// <param name="timeProvider">The time.</param>
    /// <param name="logger">The log.</param>
    /// <param name="stopping">Canceled when the host or the application stops.</param>
    public FunctionDelivery(
        ServiceBusReceivedMessage message,
        ServiceBusMessageActions actions,
        TimeSpan? maxDuration,
        TimeSpan maxRenewal,
        TimeProvider timeProvider,
        ILogger<FunctionDelivery> logger,
        CancellationToken stopping
    )
        : base(message)
    {
        _actions = actions;
        _maxDuration = maxDuration;
        _timeProvider = timeProvider;
        _logger = logger;
        _stopping = stopping;
        _lock = new(message.LockedUntil, RenewAsync, maxRenewal, timeProvider, OnLost);
    }

    public override TimeSpan? MaxDuration => _maxDuration;

    public override CancellationToken Lost => _lock.Lost;

    public override CancellationToken Stopping => _stopping;

    public override CancellationToken Abort => _stopping;

    /// <summary>Waits until the application has started, and gives the message back when it stops before that.</summary>
    /// <returns>Whether it has started.</returns>
    public async Task<bool> WaitAsync(CancellationToken applicationStarted)
    {
        if (applicationStarted.IsCancellationRequested) return true;

        var waiting = _timeProvider.GetTimestamp();
        using (var either = CancellationTokenSource.CreateLinkedTokenSource(applicationStarted, _stopping, Lost))
        {
            await Task.Delay(MaxDuration ?? Timeout.InfiniteTimeSpan, _timeProvider, either.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        if (applicationStarted.IsCancellationRequested)
        {
            if (_maxDuration is { } limit) _maxDuration = TimeSpan.FromTicks(Math.Max(( limit - _timeProvider.GetElapsedTime(waiting) ).Ticks, 1));
            return true;
        }

        await AbandonAsync(null).ConfigureAwait(false);
        return false;
    }

    /// <summary>
    ///     Throws when the message was not settled. The event is delivered again, and a function that says it succeeded would hide that.
    /// </summary>
    public void ThrowIfNotSettled()
    {
        if (!_settled) throw new InvalidOperationException($"The event {Message.MessageId} could not be settled, so it is delivered again.", _error);
    }

    public override Task CompleteAsync() => SettleAsync(_actions.CompleteMessageAsync(Message, CancellationToken.None));

    public override Task DeadLetterAsync(string reason, string? description) =>
        SettleAsync(_actions.DeadLetterMessageAsync(Message, deadLetterReason: reason, deadLetterErrorDescription: description, cancellationToken: CancellationToken.None));

    public override Task AbandonAsync(Dictionary<string, object>? properties) => SettleAsync(_actions.AbandonMessageAsync(Message, properties, CancellationToken.None));

    public ValueTask DisposeAsync() => _lock.DisposeAsync();

    private async Task SettleAsync(Task settling)
    {
        try
        {
            await settling.ConfigureAwait(false);
            _settled = true;
        }
        catch (Exception e)
        {
            _error = e;
            throw;
        }
    }

    // The host doesn't say when the lock ends then.
    private async Task<DateTimeOffset?> RenewAsync(CancellationToken cancellationToken)
    {
        await _actions.RenewMessageLockAsync(Message, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private void OnLost(Exception? exception)
    {
        if (exception is null) LogTooLong(EventId);
        else LogLost(exception, EventId);
    }

    [LoggerMessage(LogLevel.Warning, "The handler of the event {CloudEventId} goes on although its time is over; the event is delivered again")]
    private partial void LogTooLong(string cloudEventId);

    [LoggerMessage(LogLevel.Warning, "The lock of the event {CloudEventId} could not be renewed; the event may be delivered again before its handler is done")]
    private partial void LogLost(Exception exception, string cloudEventId);
}
