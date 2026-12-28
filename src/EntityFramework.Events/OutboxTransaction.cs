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
    private readonly List<WaitingPush> _pushes = [];

    public bool TryJoin(EventCommit commit)
    {
        if (CurrentTransaction() is not { } transaction) return false;

        // Without it nothing would report the commit.
        CommitInterceptor.Of(context);
        var push = new WaitingPush(commit);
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
        "{EventType} ({EventId}) was published in a transaction that was not begun by a DbContext with an outbox, and nothing reported that it was committed, so it was not pushed to clients; commit it with the DbContext's Database.CommitTransactionAsync"
    )]
    public static partial void LogCommitNotSeen(this ILogger logger, Type eventType, string eventId);
}
