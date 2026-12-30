using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>An event that is pushed to clients once a commit is seen.</summary>
/// <param name="commit">What pushes it.</param>
/// <param name="message">Its row in the outbox, or null when no outbox lists it and only the transaction matters.</param>
/// <param name="context">The context it was published with.</param>
/// <param name="logger">Where to say that it is not pushed, when nobody can know whether it was committed.</param>
internal sealed class WaitingPush(EventCommit commit, OutboxMessage? message, DbContext context, ILogger logger)
{
    private static long _published;

    private readonly WeakReference<DbContext> _context = new(context);
    private readonly DbContextId _contextId = context.ContextId;

    public string EventId => commit.EventId;

    public Type EventType => commit.EventType;

    public OutboxMessage? Message => message;

    public ILogger Logger => logger;

    public Type ContextType { get; } = context.GetType();

    /// <summary>
    ///     The context it was published with, or null when its scope is gone, which what waits for a transaction can outlive. A pooled context
    ///     can be another scope's by then, with a connection that is none of this event's business.
    /// </summary>
    public DbContext? Context => _context.TryGetTarget(out var target) && target.ContextId == _contextId ? target : null;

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

    /// <summary>A save is about to write its row, whatever became of one it had before.</summary>
    public void Saving() => IsSaved = false;

    public void Saved(long sequence) => (IsSaved, Sequence) = (true, sequence);

    public EventCommit Report()
    {
        IsReported = true;
        return commit;
    }
}
