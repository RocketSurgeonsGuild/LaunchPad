using System.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     The lease of an outbox as one sender knows it, without asking the database each time.
/// </summary>
internal sealed class HeldLease(IOutboxStore store, TimeSpan duration)
{
    private readonly Guid _holder = Guid.NewGuid();

    // When this sender last took the lease, by this process' monotonic clock. It is from before the database was asked, so the lease never ends
    // later here than it does there.
    private long _start;
    private bool _held;

    private TimeSpan Remaining => _held ? duration - Stopwatch.GetElapsedTime(_start) : TimeSpan.Zero;

    /// <summary>Makes sure this sender holds the lease for at least <paramref name="needed" />, or says that it doesn't.</summary>
    public async Task<bool> HoldAsync(TimeSpan needed, CancellationToken cancellationToken)
    {
        if (Remaining >= needed) return true;

        // The first question can use up the lease it gets, as it opens the connection. Nobody else has the lease then, so it is asked for again.
        return await TakeAsync(cancellationToken).ConfigureAwait(false)
         && ( Remaining >= needed || ( await TakeAsync(cancellationToken).ConfigureAwait(false) && Remaining >= needed ) );
    }

    /// <summary>
    ///     The same for a sender that has already read events. Once the lease has ended, another instance may have sent them, so they have to be
    ///     read again even if this one gets the lease back.
    /// </summary>
    public Task<bool> RenewAsync(TimeSpan needed, CancellationToken cancellationToken) => Remaining > TimeSpan.Zero ? HoldAsync(needed, cancellationToken) : Task.FromResult(false);

    private async Task<bool> TakeAsync(CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        _held = await store.TakeLeaseAsync(_holder, duration, cancellationToken).ConfigureAwait(false);
        _start = start;
        return _held;
    }

    /// <summary>Ends the lease, so another instance doesn't wait for it to run out.</summary>
    public async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        if (!_held) return;
        _held = false;
        await store.ReleaseLeaseAsync(_holder, cancellationToken).ConfigureAwait(false);
    }
}
