using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>An event that is pushed to clients once a commit is seen.</summary>
/// <param name="commit">What pushes it.</param>
/// <param name="message">Its row in the outbox, or null when no outbox lists it and only the transaction matters.</param>
/// <param name="context">The context that saves that row, or null when there is none.</param>
internal sealed class WaitingPush(EventCommit commit, OutboxMessage? message = null, DbContext? context = null)
{
    private static long _published;

    private readonly WeakReference<DbContext?> _context = new(context);

    public string EventId => commit.EventId;

    public Type EventType => commit.EventType;

    public OutboxMessage? Message => message;

    /// <summary>The context that saves that row, as long as something else has it: what waits for a transaction can outlive its scope.</summary>
    public DbContext? Context => _context.TryGetTarget(out var target) ? target : null;

    /// <summary>The place of its publish among all others, since one that is published first can be saved last.</summary>
    public long Order { get; } = Interlocked.Increment(ref _published);

    /// <summary>The key of its row, once it was saved.</summary>
    public long Sequence { get; private set; }

    public bool IsSaved { get; private set; }

    public bool IsReported { get; private set; }

    /// <summary>The transaction it was last saved in, which decides.</summary>
    public WaitingPushes? Transaction { get; set; }

    /// <summary>Whether its transaction may have been committed by something that says nothing about it, such as the driver's own Commit.</summary>
    public bool MayBeLost => !IsReported && Transaction is { IsObserved: false, HasEnded: false };

    public void Saved(long sequence) => (IsSaved, Sequence) = (true, sequence);

    public ValueTask ReportAsync()
    {
        IsReported = true;
        return commit.CommittedAsync();
    }
}
