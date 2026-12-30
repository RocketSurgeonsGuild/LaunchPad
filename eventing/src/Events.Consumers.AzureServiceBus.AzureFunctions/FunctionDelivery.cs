using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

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
    // The shortest and the longest lock a subscription can have.
    private static readonly TimeSpan _shortestLock = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _longestLock = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _nextTry = TimeSpan.FromSeconds(1);

    private readonly ServiceBusMessageActions _actions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<FunctionDelivery> _logger;
    private readonly CancellationToken _stopping;
    private readonly CancellationTokenSource _lost = new();
    private readonly CancellationTokenSource _done = new();
    private readonly TimeSpan _maxRenewal;
    private readonly Task _renewing;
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
        _maxRenewal = maxRenewal;
        _timeProvider = timeProvider;
        _logger = logger;
        _stopping = stopping;
        _renewing = RenewAsync();
    }

    public override TimeSpan? MaxDuration => _maxDuration;

    public override CancellationToken Lost => _lost.Token;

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

    public async ValueTask DisposeAsync()
    {
        await _done.CancelAsync().ConfigureAwait(false);
        await _renewing.ConfigureAwait(false);
        _done.Dispose();
        _lost.Dispose();
    }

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

    private async Task RenewAsync()
    {
        var now = _timeProvider.GetUtcNow();
        var last = now + _maxRenewal;
        var left = Message.LockedUntil - now;
        var duration = TimeSpan.FromTicks(Math.Clamp(left.Ticks, _shortestLock.Ticks, _longestLock.Ticks));
        var end = now + duration;
        // A worker that is busy or just started gets the message late, when there may be little left of the lock.
        var next = left > TimeSpan.Zero ? TimeSpan.FromTicks(Math.Min(left.Ticks, duration.Ticks)) / 2 : TimeSpan.Zero;
        while (true)
        {
            await Task.Delay(next, _timeProvider, _done.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (_done.IsCancellationRequested) return;

            now = _timeProvider.GetUtcNow();
            if (now >= last)
            {
                // Another instance gets the event when the lock ends.
                if (end > now) await Task.Delay(end - now, _timeProvider, _done.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                if (_done.IsCancellationRequested) return;
                LogTooLong(EventId);
                await _lost.CancelAsync().ConfigureAwait(false);
                return;
            }

            try
            {
                // Until the lock's end nobody else gets the event, so a handler isn't stopped for a connection that was away for a moment.
                using var renewal = new CancellationTokenSource(end > now ? end - now : TimeSpan.Zero, _timeProvider);
                using var either = CancellationTokenSource.CreateLinkedTokenSource(renewal.Token, _done.Token);
                await _actions.RenewMessageLockAsync(Message, either.Token).WaitAsync(either.Token).ConfigureAwait(false);
                end = now + duration;
                next = duration / 2;
            }
            catch (Exception) when (_done.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                left = end - _timeProvider.GetUtcNow();
                if (left <= TimeSpan.Zero)
                {
                    LogLost(e, EventId);
                    await _lost.CancelAsync().ConfigureAwait(false);
                    return;
                }

                next = left < _nextTry ? left : _nextTry;
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "The handler of the event {CloudEventId} goes on although its time is over; the event is delivered again")]
    private partial void LogTooLong(string cloudEventId);

    [LoggerMessage(LogLevel.Warning, "The lock of the event {CloudEventId} could not be renewed; the event may be delivered again before its handler is done")]
    private partial void LogLost(Exception exception, string cloudEventId);
}
