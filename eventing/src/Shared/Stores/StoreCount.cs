namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What was counted last in an outbox or an inbox. A meter asks for its gauges in a call that can't wait for a database, so they answer with
///     this.
/// </summary>
/// <param name="name">The name of the outbox or the inbox.</param>
/// <param name="interval">How long a number is the answer for everybody who asks.</param>
/// <param name="timeProvider">The clock.</param>
/// <param name="count">Counts.</param>
/// <param name="failed">Is told why it could not be counted, once until it can be again.</param>
internal sealed class StoreCount<T>(string name, TimeSpan interval, TimeProvider timeProvider, Func<CancellationToken, Task<T>> count, Action<Exception, string> failed) : IDisposable
    where T : class
{
    // How many intervals a number is good for while the next one doesn't come.
    private const int GoodFor = 3;

    private readonly SemaphoreSlim _turn = new(1, 1);
    private volatile Counted? _last;
    private bool _hasFailed;

    public string Name => name;

    /// <summary>What was counted last, or null when that is too long ago.</summary>
    public T? Last => _last is { } last && timeProvider.GetElapsedTime(last.At) < last.Interval * GoodFor ? last.Value : null;

    /// <summary>Counts, unless that was done within the interval.</summary>
    public Task<T> GetAsync(CancellationToken cancellationToken) => CountAsync(null, cancellationToken);

    /// <summary>Counts for the gauges, whatever was counted a moment ago. When it fails there is no number, which was logged.</summary>
    /// <param name="next">How long until it is called again.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task RefreshAsync(TimeSpan next, CancellationToken cancellationToken)
    {
        try
        {
            await CountAsync(next, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested || _hasFailed)
        {
            // It is logged, or the application stops.
        }
    }

    public void Dispose() => _turn.Dispose();

    private async Task<T> CountAsync(TimeSpan? next, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var last = _last;
            if (next is null && last is { } && timeProvider.GetElapsedTime(last.At) < interval) return last.Value;

            var at = timeProvider.GetTimestamp();
            var value = await count(cancellationToken).ConfigureAwait(false);
            // A health check doesn't know when the gauges are counted for again.
            _last = new(value, at, next ?? last?.Interval ?? interval);
            _hasFailed = false;
            return value;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            // An old answer is worse than none.
            _last = null;
            // Whatever is wrong with the database, who sends or cleans says so too.
            if (!_hasFailed) failed(e, name);
            _hasFailed = true;
            throw;
        }
        finally
        {
            _turn.Release();
        }
    }

    private sealed record Counted(T Value, long At, TimeSpan Interval);
}
