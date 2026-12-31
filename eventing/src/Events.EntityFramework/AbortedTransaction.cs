using System.Data;
using System.Data.Common;
using System.Transactions;

using Microsoft.EntityFrameworkCore;

using IsolationLevel = System.Data.IsolationLevel;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     Finds out that a commit keeps nothing and doesn't say so.
/// </summary>
/// <remarks>
///     <para>
///         After a statement in a transaction failed, PostgreSQL answers its commit with a rollback, and Npgsql doesn't say so. It refuses every
///         other statement by then, so one is tried before the commit. It reads no table, which would make serializable transactions conflict, and
///         end the transaction where the application has not migrated that table yet.
///     </para>
///     <para>
///         On SQL Server a statement can leave a transaction of its own open inside this one, as a procedure does that times out between its BEGIN
///         and its COMMIT. The commit then only ends that one, and the connection, when it is closed, rolls all of it back. After the commit the
///         driver still knows that a transaction is open, and refuses to begin another.
///     </para>
/// </remarks>
/// <param name="waiting">The events that wait for a transaction that no DbContext commits, which this asks when it is about to be committed.</param>
internal sealed class AbortedTransaction(WaitingPushes waiting) : IEnlistmentNotification
{
    // A statement that failed by itself, as one that took too long does, has aborted the transaction where that is what a failure does, and the
    // next one says so. One that lost the connection is for the caller, whose execution strategy knows whether to try all of it again.
    private const int Attempts = 2;

    /// <summary>Tries a statement in a transaction that is about to be committed.</summary>
    /// <returns>Why nothing will be committed, or null when nothing says so.</returns>
    public static DbException? Before(DbTransaction transaction) =>
        transaction.Connection is { } connection ? Refusal(connection, transaction) : null;

    /// <inheritdoc cref="Before" />
    public static async Task<DbException?> BeforeAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (transaction.Connection is not { } connection) return null;
        var command = Command(connection, transaction);
        await using var disposed = command.ConfigureAwait(false);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return null;
            }
            catch (DbException e) when (connection.State == ConnectionState.Open && !cancellationToken.IsCancellationRequested)
            {
                if (IsRefusal(e)) return e;
                if (attempt == Attempts) return null;
            }
        }
    }

    /// <summary>Begins another transaction on the connection of one whose commit has just returned.</summary>
    public static CommitAnswer After(DbContext? context, DbTransaction committed)
    {
        // Such a database has one writer at a time, and this would wait for it. A transaction in another doesn't go with that.
        if (context is null || context.BeginsStricter()) return CommitAnswer.Kept;
        var connection = context.Database.GetDbConnection();
        try
        {
            var next = connection.BeginTransaction(IsolationLevel.ReadCommitted);
            context.Began(next);
            next.Rollback();
            // Npgsql has one object for all the transactions of a connection, and Entity Framework Core still has it.
            if (next != committed) next.Dispose();
            return CommitAnswer.Kept;
        }
        catch (Exception e) when (e is DbException or InvalidOperationException)
        {
            return Answer(connection, e);
        }
    }

    /// <inheritdoc cref="After" />
    public static async Task<CommitAnswer> AfterAsync(DbContext? context, DbTransaction committed)
    {
        if (context is null || context.BeginsStricter()) return CommitAnswer.Kept;
        var connection = context.Database.GetDbConnection();
        try
        {
            var next = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, CancellationToken.None).ConfigureAwait(false);
            context.Began(next);
            await next.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            if (next != committed) await next.DisposeAsync().ConfigureAwait(false);
            return CommitAnswer.Kept;
        }
        catch (Exception e) when (e is DbException or InvalidOperationException)
        {
            return Answer(connection, e);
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
        catch (InvalidOperationException)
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
            if (context.Database.GetDbConnection() is not { State: ConnectionState.Open } connection) return false;
            using var command = Command(connection, null);
            // The one thing that is asked of one database by its name. No driver says whether a transaction is still open when the one it was
            // enlisted in is over, and it refuses to begin one until then.
            var isSqlServer = context.Database.ProviderName == "Microsoft.EntityFrameworkCore.SqlServer";
            if (isSqlServer) command.CommandText = "SELECT @@TRANCOUNT";
            return isSqlServer ? command.ExecuteScalar() is int and > 1 : Refusal(connection, null) is { };
        }
        catch (DbException)
        {
            // The commit itself says what is wrong with the connection.
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    private static DbException? Refusal(DbConnection connection, DbTransaction? transaction)
    {
        using var command = Command(connection, transaction);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                command.ExecuteScalar();
                return null;
            }
            catch (DbException e) when (connection.State == ConnectionState.Open)
            {
                if (IsRefusal(e)) return e;
                if (attempt == Attempts) return null;
            }
        }
    }

    // The SQL standard's class of errors for the state of a transaction, among them PostgreSQL's 25P02. Any other says something about the
    // statement, which not every database knows, or about the connection.
    public static bool IsRefusal(DbException exception) => exception.SqlState?.StartsWith("25", StringComparison.Ordinal) is true;

    // The driver refuses by itself, without asking the database, so the connection is as good as it was. One that is lost says nothing.
    private static CommitAnswer Answer(DbConnection connection, Exception exception) =>
        exception is InvalidOperationException && connection.State == ConnectionState.Open ? CommitAnswer.Nothing : CommitAnswer.Unknown;

    private static DbCommand Command(DbConnection connection, DbTransaction? transaction)
    {
        var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        command.Transaction = transaction;
        return command;
    }
}

/// <summary>What became of a transaction whose commit returned without an error.</summary>
internal enum CommitAnswer
{
    Kept,

    /// <summary>The transaction is still open, and is rolled back when its connection is closed.</summary>
    Nothing,

    /// <summary>The connection was lost before it could be asked.</summary>
    Unknown,
}
