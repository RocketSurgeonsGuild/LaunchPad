using System.Data;
using System.Data.Common;
using System.Transactions;

using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Finds out that a commit would keep nothing and not say so, before it is asked for.
/// </summary>
/// <remarks>
///     <para>
///         After a statement in a transaction failed, PostgreSQL answers its commit with a rollback, and Npgsql doesn't say so. It refuses every
///         other statement by then, even one that reads no table and so locks nothing.
///     </para>
///     <para>
///         SQL Server commits what the other statements did, or has ended the transaction, and then the commit fails. But a statement can leave a
///         transaction of its own open inside this one, as a procedure does that times out between its BEGIN and its COMMIT. The commit then only
///         ends that one, and the connection, when it is closed, rolls all of it back.
///     </para>
/// </remarks>
/// <param name="waiting">The events that wait for a transaction that no DbContext commits, which this asks when it is about to be committed.</param>
internal sealed class AbortedTransaction(WaitingPushes waiting) : IEnlistmentNotification
{
    // in_failed_sql_transaction
    private const string SqlState = "25P02";

    public static bool Check(DbContext? context, DbTransaction transaction) => Check(context, transaction.Connection, transaction);

    public static async Task<bool> CheckAsync(DbContext? context, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (transaction.Connection is not { } connection) return false;
        var command = Command(context, connection, transaction);
        await using var disposed = command.ConfigureAwait(false);
        try
        {
            return IsNested(context, await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (DbException e) when (e.SqlState == SqlState)
        {
            return true;
        }
    }

    private static bool Check(DbContext? context, DbConnection? connection, DbTransaction? transaction)
    {
        if (connection is null) return false;
        using var command = Command(context, connection, transaction);
        try
        {
            return IsNested(context, command.ExecuteScalar());
        }
        catch (DbException e) when (e.SqlState == SqlState)
        {
            return true;
        }
    }

    private static bool IsNested(DbContext? context, object? answer) => context?.IsSqlServer() == true && answer is int and > 1;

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
            return context.Database.GetDbConnection() is { State: ConnectionState.Open } connection && Check(context, connection, null);
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private static DbCommand Command(DbContext? context, DbConnection connection, DbTransaction? transaction)
    {
        var command = connection.CreateCommand();
        command.CommandText = context?.IsSqlServer() == true ? "SELECT @@TRANCOUNT" : "SELECT 1";
        command.Transaction = transaction;
        return command;
    }
}
