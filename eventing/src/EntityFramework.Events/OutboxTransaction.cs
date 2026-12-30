using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Makes an event that only hosts over a client transport list wait for the transaction of the scope's DbContext, if one is open.
/// </summary>
internal sealed class OutboxTransaction<TContext>(TContext context, ILogger<OutboxTransaction<TContext>> logger) : IEventTransaction, IDisposable
    where TContext : DbContext
{
    // Events that only clients get can be published in parallel, and a DbContext can't be used so.
    private readonly Lock _lock = new();
    private readonly List<WaitingPush> _pushes = [];

    public bool TryJoin(EventCommit commit)
    {
        lock (_lock) return Join(commit);
    }

    private bool Join(EventCommit commit)
    {
        if (CurrentTransaction() is not { } transaction) return false;

        // Without it nothing would report the commit.
        CommitInterceptor.Of(context);
        var push = new WaitingPush(commit, null, context, logger);
        transaction.Add(push);
        _pushes.Add(push);
        return true;
    }

    public void Dispose()
    {
        foreach (var push in _pushes.Where(push => push.MayBeLost)) logger.LogCommitNotSeen(push.EventType, push.EventId);
        _pushes.Clear();
    }

    private WaitingPushes? CurrentTransaction()
    {
        try
        {
            return CommitInterceptor.CurrentTransaction(context);
        }
        // The application is done with its context, and this event has nothing to do with it.
        catch (ObjectDisposedException)
        {
            return null;
        }
    }
}

internal static partial class Log
{
    [LoggerMessage(
        LogLevel.Warning,
        "{EventType} ({CloudEventId}) was published in a transaction that was not begun by a DbContext with an outbox, and nothing reported that it was committed, so it was not pushed to clients; commit it with the DbContext's Database.CommitTransactionAsync"
    )]
    public static partial void LogCommitNotSeen(this ILogger logger, Type eventType, string cloudEventId);

    [LoggerMessage(
        LogLevel.Warning,
        "{EventType} ({CloudEventId}) was not pushed to clients: its transaction was committed, but a rollback to a savepoint may have undone it, or it was published before another DbContext joined the transaction, and it has no row in an outbox that says it is still there"
    )]
    public static partial void LogInDoubt(this ILogger logger, Type eventType, string cloudEventId);

    [LoggerMessage(
        LogLevel.Warning,
        "{EventType} ({CloudEventId}) was not pushed to clients: a statement in its transaction failed, or left a transaction of its own open inside it, so the database committed nothing, though the commit reported no error"
    )]
    public static partial void LogNothingCommitted(this ILogger logger, Exception? exception, Type eventType, string cloudEventId);

    [LoggerMessage(LogLevel.Warning, "{EventType} ({CloudEventId}) was not pushed to clients: nothing says whether its transaction was committed, as the commit failed or the connection was lost")]
    public static partial void LogCommitUnknown(this ILogger logger, Exception? exception, Type eventType, string cloudEventId);
}
