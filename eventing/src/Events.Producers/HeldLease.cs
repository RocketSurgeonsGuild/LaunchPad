namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>Whether a sender can send with the lease.</summary>
internal enum LeaseAnswer
{
    /// <summary>It has the lease for as long as it needs.</summary>
    Held,

    /// <summary>Another sender has it.</summary>
    Elsewhere,

    /// <summary>Nobody else has it, but the database took so long to answer that too little is left of it.</summary>
    TooLate,
}

/// <summary>
///     The lease of an outbox as one sender knows it, without asking the database each time.
/// </summary>
internal sealed class HeldLease(IOutboxStore store, TimeSpan duration, TimeProvider timeProvider)
{
    private static readonly TimeSpan _longestDoubt = TimeSpan.FromSeconds(5);

    private readonly Guid _holder = Guid.NewGuid();

    // When this sender last took the lease, by the timestamps of its TimeProvider, which only go forward. It is from before the database was asked, so the lease never ends
    // later here than it does there.
    private long _start;
    private bool _held;

    // Whether the store may have given it to this sender: a question that was cancelled or failed can have been answered all the same.
    private bool _mayBeHeld;

    /// <summary>Whether nobody knows if this sender has the lease, as the store didn't answer when it was asked for it.</summary>
    public bool IsInDoubt => _mayBeHeld && !_held;

    private TimeSpan Remaining => _held ? duration - timeProvider.GetElapsedTime(_start) : TimeSpan.Zero;

    /// <summary>Makes sure this sender holds the lease for at least <paramref name="needed" />, or says why it doesn't.</summary>
    public async Task<LeaseAnswer> HoldAsync(TimeSpan needed, CancellationToken cancellationToken)
    {
        // The first question can use up the lease it gets, as it opens the connection. Nobody else has the lease then, so it is asked for again.
        for (var questions = 0; Remaining < needed; questions++)
        {
            if (questions == 2) return LeaseAnswer.TooLate;
            if (!await TakeAsync(cancellationToken).ConfigureAwait(false)) return LeaseAnswer.Elsewhere;
        }

        return LeaseAnswer.Held;
    }

    /// <summary>
    ///     The same for a sender that has already read events. Once the lease has ended, another instance may have sent them, so they have to be
    ///     read again even if this one gets the lease back.
    /// </summary>
    public Task<LeaseAnswer> RenewAsync(TimeSpan needed, CancellationToken cancellationToken) =>
        Remaining > TimeSpan.Zero ? HoldAsync(needed, cancellationToken) : Task.FromResult(_held ? LeaseAnswer.TooLate : LeaseAnswer.Elsewhere);

    private async Task<bool> TakeAsync(CancellationToken cancellationToken)
    {
        var start = timeProvider.GetTimestamp();
        _mayBeHeld = true;
        _held = await store.TakeLeaseAsync(_holder, duration, cancellationToken).ConfigureAwait(false);
        (_start, _mayBeHeld) = (start, _held);
        return _held;
    }

    /// <summary>Ends the lease, so another instance doesn't wait for it to run out.</summary>
    public async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        if (!_mayBeHeld) return;
        // The store that didn't answer then may not answer now, and an application that stops doesn't wait for a lease it probably hasn't got.
        using var doubt = new CancellationTokenSource(_held ? Timeout.InfiniteTimeSpan : _longestDoubt, timeProvider);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(doubt.Token, cancellationToken);
        (_held, _mayBeHeld) = (false, false);
        await store.ReleaseLeaseAsync(_holder, limit.Token).ConfigureAwait(false);
    }
}
