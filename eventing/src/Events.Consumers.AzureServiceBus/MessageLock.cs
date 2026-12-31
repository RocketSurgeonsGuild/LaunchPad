namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     Renews the lock of a message until it is disposed, where the client doesn't.
/// </summary>
internal sealed class MessageLock : IAsyncDisposable
{
    // The shortest and the longest lock a subscription can have.
    private static readonly TimeSpan _shortest = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _longest = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _nextTry = TimeSpan.FromSeconds(1);

    private readonly Func<CancellationToken, Task<DateTimeOffset?>> _renew;
    private readonly TimeSpan _maxRenewal;
    private readonly TimeProvider _timeProvider;
    private readonly Action<Exception?> _onLost;
    private readonly CancellationTokenSource _lost = new();
    private readonly CancellationTokenSource _done = new();
    private readonly Task _renewing;

    /// <summary>Starts to renew the lock.</summary>
    /// <param name="lockedUntil">When the lock ends, unless it is renewed.</param>
    /// <param name="renew">Renews it once and says when it ends then, or null where that isn't known: it is as long as it was to begin with.</param>
    /// <param name="maxRenewal">How long it is renewed.</param>
    /// <param name="timeProvider">The time.</param>
    /// <param name="onLost">Hears of a lock that ended: why it could not be renewed, or null when it was renewed for long enough.</param>
    public MessageLock(DateTimeOffset lockedUntil, Func<CancellationToken, Task<DateTimeOffset?>> renew, TimeSpan maxRenewal, TimeProvider timeProvider, Action<Exception?> onLost)
    {
        _renew = renew;
        _maxRenewal = maxRenewal;
        _timeProvider = timeProvider;
        _onLost = onLost;
        _renewing = RenewAsync(lockedUntil);
    }

    /// <summary>Cancelled when another instance can get the message.</summary>
    public CancellationToken Lost => _lost.Token;

    public async ValueTask DisposeAsync()
    {
        await _done.CancelAsync().ConfigureAwait(false);
        await _renewing.ConfigureAwait(false);
        _done.Dispose();
        _lost.Dispose();
    }

    private async Task RenewAsync(DateTimeOffset lockedUntil)
    {
        var now = _timeProvider.GetUtcNow();
        var last = now + _maxRenewal;
        var left = lockedUntil - now;
        var duration = Duration(left);
        var end = now + duration;
        // A process that is busy or just started gets the message late, when there may be little left of the lock.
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
                await LoseAsync(null).ConfigureAwait(false);
                return;
            }

            try
            {
                // Until the lock's end nobody else gets the event, so nothing is given up for a connection that was away for a moment.
                using var renewal = new CancellationTokenSource(end > now ? end - now : TimeSpan.Zero, _timeProvider);
                using var either = CancellationTokenSource.CreateLinkedTokenSource(renewal.Token, _done.Token);
                var until = await _renew(either.Token).WaitAsync(either.Token).ConfigureAwait(false);
                // The broker's clock may be another, so what it says is not taken for less or more than a lock can be.
                if (until is { } known) duration = Duration(known - now);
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
                    await LoseAsync(e).ConfigureAwait(false);
                    return;
                }

                next = left < _nextTry ? left : _nextTry;
            }
        }
    }

    private static TimeSpan Duration(TimeSpan left) => TimeSpan.FromTicks(Math.Clamp(left.Ticks, _shortest.Ticks, _longest.Ticks));

    private Task LoseAsync(Exception? exception)
    {
        _onLost(exception);
        return _lost.CancelAsync();
    }
}
