using System.Data.Common;
using System.Runtime.CompilerServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     While the handler of a received event runs, keeps every DbContext on its connection in the inbox's transaction, and keeps the handler from
///     ending that. Every context with an inbox has it among Entity Framework Core's services, where it comes before the interceptors an
///     application adds.
/// </summary>
internal sealed class InboxInterceptor : IDbTransactionInterceptor, IDbConnectionInterceptor, IDbCommandInterceptor
{
    // The connections of inboxes whose handlers run, with their transactions. Entity Framework Core forgets a transaction whose connection was lost
    // or that was disposed, connects again when it has to, and would commit what the handler does next by itself, with any context on the connection.
    private static readonly ConditionalWeakTable<DbConnection, DbTransaction> _inboxes = [];

    // The same transactions, as one that is over doesn't say any more which connection it had.
    private static readonly ConditionalWeakTable<DbTransaction, DbConnection> _transactions = [];

    /// <summary>Keeps every context that uses a connection in the inbox's transaction, until it is disposed.</summary>
    public static IDisposable KeepIn(DbConnection connection, DbTransaction transaction)
    {
        _inboxes.Add(connection, transaction);
        _transactions.Add(transaction, connection);
        return new Kept(connection, transaction);
    }

    /// <summary>Whether a context has it, as every context with an inbox does that the application's services made.</summary>
    public static bool IsIn(DbContext context) => ( (IInfrastructure<IServiceProvider>)context ).Instance.GetServices<IInterceptor>().OfType<InboxInterceptor>().Any();

    InterceptionResult IDbConnectionInterceptor.ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result)
    {
        ThrowIfOutsideInbox(connection, null);
        return result;
    }

    ValueTask<InterceptionResult> IDbConnectionInterceptor.ConnectionOpeningAsync(DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken)
    {
        ThrowIfOutsideInbox(connection, null);
        return new(result);
    }

    InterceptionResult<DbDataReader> IDbCommandInterceptor.ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return result;
    }

    ValueTask<InterceptionResult<DbDataReader>> IDbCommandInterceptor.ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return new(result);
    }

    InterceptionResult<int> IDbCommandInterceptor.NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return result;
    }

    ValueTask<InterceptionResult<int>> IDbCommandInterceptor.NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return new(result);
    }

    InterceptionResult<object> IDbCommandInterceptor.ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return result;
    }

    ValueTask<InterceptionResult<object>> IDbCommandInterceptor.ScalarExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken)
    {
        ThrowIfOutsideInbox(command.Connection, command.Transaction);
        return new(result);
    }

    InterceptionResult<DbTransaction> IDbTransactionInterceptor.TransactionStarting(DbConnection connection, TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
    {
        ThrowIfOutsideInbox(connection, null);
        return result;
    }

    ValueTask<InterceptionResult<DbTransaction>> IDbTransactionInterceptor.TransactionStartingAsync(
        DbConnection connection,
        TransactionStartingEventData eventData,
        InterceptionResult<DbTransaction> result,
        CancellationToken cancellationToken
    )
    {
        ThrowIfOutsideInbox(connection, null);
        return new(result);
    }

    InterceptionResult IDbTransactionInterceptor.TransactionCommitting(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
    {
        ThrowIfInbox(transaction, "commit");
        return result;
    }

    ValueTask<InterceptionResult> IDbTransactionInterceptor.TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken
    )
    {
        ThrowIfInbox(transaction, "commit");
        return new(result);
    }

    InterceptionResult IDbTransactionInterceptor.TransactionRollingBack(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
    {
        ThrowIfInbox(transaction, "roll back");
        return result;
    }

    ValueTask<InterceptionResult> IDbTransactionInterceptor.TransactionRollingBackAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken
    )
    {
        ThrowIfInbox(transaction, "roll back");
        return new(result);
    }

    private static void ThrowIfOutsideInbox(DbConnection? connection, DbTransaction? transaction)
    {
        if (connection is null || !_inboxes.TryGetValue(connection, out var inbox) || transaction == inbox) return;
        throw new InvalidOperationException(
            "The inbox's transaction is gone, as its connection was lost or the handler of the received event ended it, so nothing the handler does with its DbContext can be saved with the event any more. The event is delivered again."
        );
    }

    private static void ThrowIfInbox(DbTransaction transaction, string what)
    {
        if (!_transactions.TryGetValue(transaction, out _)) return;
        throw new InvalidOperationException(
            $"The handler of a received event can't {what} the inbox's transaction, which records the event with the handler's changes. Answer Done to commit it, and Retry, Reject or an exception to roll it back; a savepoint undoes a part of it."
        );
    }

    private sealed class Kept(DbConnection connection, DbTransaction transaction) : IDisposable
    {
        public void Dispose()
        {
            _inboxes.Remove(connection);
            _transactions.Remove(transaction);
        }
    }
}
