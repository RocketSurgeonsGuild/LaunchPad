using System.Collections.Concurrent;
using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     Knows who waits to write to a file of SQLite, which the file itself doesn't say: its client asks again and again until the writer before
///     it is done, inside the call that begins a transaction or runs a statement. While a writer is known to be at work, a call that has begun
///     and not returned is one that waits for it. A transaction that couldn't begin stays counted, as Entity Framework Core doesn't tell of it.
/// </summary>
internal sealed class SqliteWriters : DbCommandInterceptor, IDbTransactionInterceptor
{
    private readonly ConcurrentDictionary<string, int> _begun = new();
    private readonly ConcurrentDictionary<string, int> _read = new();

    /// <summary>How many transactions and statements that write have begun and not returned.</summary>
    public int Waiting(string connectionString) => _begun.GetValueOrDefault(connectionString);

    /// <summary>How many queries were answered.</summary>
    public int Answered(string connectionString) => _read.GetValueOrDefault(connectionString);

    public InterceptionResult<DbTransaction> TransactionStarting(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
    {
        Begin(connection);
        return result;
    }

    public ValueTask<InterceptionResult<DbTransaction>> TransactionStartingAsync(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result, CancellationToken cancellationToken = default) =>
        new(TransactionStarting(connection, eventData, result));

    public DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        End(connection);
        return result;
    }

    public ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken = default) =>
        new(TransactionStarted(connection, eventData, result));

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Begin(command.Connection!);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
        new(NonQueryExecuting(command, eventData, result));

    public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    {
        End(command.Connection!);
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default) =>
        new(NonQueryExecuted(command, eventData, result));

    // Entity Framework Core saves changes with a reader, even where nothing comes back. A query is left out, as it waits for nobody.
    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        if (Writes(eventData)) Begin(command.Connection!);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default) =>
        new(ReaderExecuting(command, eventData, result));

    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        if (Writes(eventData)) End(command.Connection!);
        _read.AddOrUpdate(command.Connection!.ConnectionString, 1, static (_, count) => count + 1);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default) =>
        new(ReaderExecuted(command, eventData, result));

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
    {
        if (Writes(eventData)) End(command.Connection!);
    }

    public override Task CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        CommandFailed(command, eventData);
        return Task.CompletedTask;
    }

    public override void CommandCanceled(DbCommand command, CommandEndEventData eventData)
    {
        if (Writes(eventData)) End(command.Connection!);
    }

    public override Task CommandCanceledAsync(DbCommand command, CommandEndEventData eventData, CancellationToken cancellationToken = default)
    {
        CommandCanceled(command, eventData);
        return Task.CompletedTask;
    }

    private static bool Writes(CommandEventData eventData) =>
        eventData.ExecuteMethod == DbCommandMethod.ExecuteNonQuery || ( eventData.ExecuteMethod == DbCommandMethod.ExecuteReader && eventData.CommandSource == CommandSource.SaveChanges );

    private void Begin(DbConnection connection) => _begun.AddOrUpdate(connection.ConnectionString, 1, static (_, count) => count + 1);

    private void End(DbConnection connection) => _begun.AddOrUpdate(connection.ConnectionString, 0, static (_, count) => count - 1);
}
