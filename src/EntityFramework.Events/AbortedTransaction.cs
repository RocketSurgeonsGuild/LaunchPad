using System.Data;
using System.Data.Common;
using System.Transactions;

using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Finds out that a transaction is aborted, before it is committed: after a statement in it failed, PostgreSQL answers the commit with a
///     rollback, and Npgsql doesn't say so. It refuses every other statement by then, even one that reads no table and so locks nothing.
/// </summary>
/// <param name="waiting">The events that wait for a transaction that no DbContext commits, which this asks when it is about to be committed.</param>
internal sealed class AbortedTransaction(WaitingPushes waiting) : IEnlistmentNotification
{
    // in_failed_sql_transaction
    private const string SqlState = "25P02";

    public static bool Check(DbConnection? connection, DbTransaction? transaction)
    {
        if (connection is null) return false;
        using var command = Command(connection, transaction);
        try
        {
            command.ExecuteNonQuery();
            return false;
        }
        catch (DbException e) when (e.SqlState == SqlState)
        {
            return true;
        }
    }

    public static async Task<bool> CheckAsync(DbConnection? connection, DbTransaction? transaction, CancellationToken cancellationToken)
    {
        if (connection is null) return false;
        var command = Command(connection, transaction);
        await using var disposed = command.ConfigureAwait(false);
        try
        {
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return false;
        }
        catch (DbException e) when (e.SqlState == SqlState)
        {
            return true;
        }
    }

    // Only on a connection that is open: a closed one was given back to its pool, which resets it, and that makes the commit fail aloud. With
    // "No Reset On Close" it doesn't, and nothing says so.
    void IEnlistmentNotification.Prepare(PreparingEnlistment preparingEnlistment)
    {
        try
        {
            waiting.IsAborted = waiting.Waiting.Select(push => push.Context).OfType<DbContext>().Distinct().Any(IsAborted);
        }
        catch (Exception e) when (e is DbException or InvalidOperationException)
        {
            // The commit itself says what is wrong with the connection.
        }

        preparingEnlistment.Prepared();
    }

    void IEnlistmentNotification.Commit(Enlistment enlistment) => enlistment.Done();

    void IEnlistmentNotification.Rollback(Enlistment enlistment) => enlistment.Done();

    void IEnlistmentNotification.InDoubt(Enlistment enlistment) => enlistment.Done();

    private static bool IsAborted(DbContext context)
    {
        try
        {
            return context.Database.GetDbConnection() is { State: ConnectionState.Open } connection && Check(connection, null);
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private static DbCommand Command(DbConnection connection, DbTransaction? transaction)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        command.Transaction = transaction;
        return command;
    }
}
