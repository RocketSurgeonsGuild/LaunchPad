using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Transactions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Sees when a DbContext commits what it saves, and pushes the events that wait for it to clients. Every context with an outbox has one of its
///     own, among Entity Framework Core's services for it, where it comes before the interceptors an application adds. While the handler of a
///     received event runs, it also keeps the contexts on its connection in the inbox's transaction.
/// </summary>
internal sealed class CommitInterceptor : ISaveChangesInterceptor, IDbTransactionInterceptor, IDbConnectionInterceptor, IDbCommandInterceptor, IResettableService
{
    // Published, and not saved yet. An event saved with acceptAllChangesOnSuccess: false stays, as it is saved again when its transaction fails.
    private readonly List<WaitingPush> _unsaved = [];

    // The connections of inboxes whose handlers run, with their transactions. Entity Framework Core forgets a transaction whose connection was lost
    // or that was disposed, connects again when it has to, and would commit what the handler does next by itself, with any context on the connection.
    private static readonly ConditionalWeakTable<DbConnection, DbTransaction> _inboxes = [];

    /// <summary>Keeps every context that uses a connection in the inbox's transaction, until it is disposed.</summary>
    public static IDisposable KeepIn(DbConnection connection, DbTransaction transaction)
    {
        _inboxes.Add(connection, transaction);
        return new Kept(connection);
    }

    /// <summary>The one of a context.</summary>
    /// <exception cref="InvalidOperationException">The context was made without the application's services, so nothing says when it commits.</exception>
    public static CommitInterceptor Of(DbContext context) =>
        Find(context)
     ?? throw new InvalidOperationException(
            $"{context.GetType()} was not configured by the application's services, so nothing says when its changes are committed and an event can be pushed to clients; register it with AddDbContext, under its own type."
        );

    /// <summary>Whether a context has one, as every context with an outbox or an inbox does that the application's services made.</summary>
    public static bool IsIn(DbContext context) => Find(context) is { };

    /// <summary>The transaction that is open now, of the context or around it, or null.</summary>
    /// <exception cref="InvalidOperationException">The handler of a received event runs, and the inbox's transaction is gone.</exception>
    public static WaitingPushes? CurrentTransaction(DbContext context)
    {
        var current = Current(context);
        if (current is null) ThrowIfOutsideInbox(context.Database.GetDbConnection(), null);
        return current;
    }

    private static WaitingPushes? Current(DbContext context)
    {
        var database = context.Database;
        // It is still the current one while the end of it is being reported, and for a context it was given to by another.
        if (database.CurrentTransaction is { } transaction) return WaitingPushes.Of(transaction.GetDbTransaction()) is { HasEnded: false } waiting ? waiting : null;

        // What Entity Framework Core looks at before it begins a transaction for a save.
        return database.GetService<IDbContextTransactionManager>() is ITransactionEnlistmentManager manager && ( manager.EnlistedTransaction ?? Ambient(manager) ) is { } ambient
            ? WaitingPushes.Of(ambient)
            : null;

        static Transaction? Ambient(ITransactionEnlistmentManager manager)
        {
            try
            {
                return manager.CurrentAmbientTransaction;
            }
            // After TransactionScope.Complete() nothing says any more which one it is.
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    public void WaitForSave(WaitingPush push) => _unsaved.Add(push);

    InterceptionResult<int> ISaveChangesInterceptor.SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Saving(eventData.Context);
        return result;
    }

    ValueTask<InterceptionResult<int>> ISaveChangesInterceptor.SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken)
    {
        Saving(eventData.Context);
        return new(result);
    }

    int ISaveChangesInterceptor.SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WaitingPushes.Report(Saved(eventData.Context));
        return result;
    }

    async ValueTask<int> ISaveChangesInterceptor.SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken)
    {
        await WaitingPushes.ReportAsync(Saved(eventData.Context)).ConfigureAwait(false);
        return result;
    }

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

    DbTransaction IDbTransactionInterceptor.TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
    {
        WaitingPushes.Began(result, eventData.Context);
        return result;
    }

    ValueTask<DbTransaction> IDbTransactionInterceptor.TransactionStartedAsync(DbConnection connection, TransactionEndEventData eventData, DbTransaction result, CancellationToken cancellationToken)
    {
        WaitingPushes.Began(result, eventData.Context);
        return new(result);
    }

    DbTransaction IDbTransactionInterceptor.TransactionUsed(DbConnection connection, TransactionEventData eventData, DbTransaction result)
    {
        WaitingPushes.Used(result, eventData.Context);
        return result;
    }

    ValueTask<DbTransaction> IDbTransactionInterceptor.TransactionUsedAsync(DbConnection connection, TransactionEventData eventData, DbTransaction result, CancellationToken cancellationToken)
    {
        WaitingPushes.Used(result, eventData.Context);
        return new(result);
    }

    InterceptionResult IDbTransactionInterceptor.TransactionCommitting(DbTransaction transaction, TransactionEventData eventData, InterceptionResult result)
    {
        ThrowIfInbox(transaction, "commit");
        if (WaitingPushes.Find(transaction) is not { Waiting: not [] } waiting) return result;
        if (AbortedTransaction.Before(transaction) is { } failure)
        {
            waiting.Aborted(failure);
            return result;
        }

        HashSet<WaitingPush> read = [];
        foreach (var (pushes, query) in Rows(waiting.ToRead(), transaction, eventData.Context))
        {
            try
            {
                Check(waiting, pushes, [.. query], read);
            }
            catch (InvalidOperationException e) when (e.InnerException is null)
            {
                // A strategy that retries, outside of which the transaction is being committed, refuses the query. Nothing was sent.
            }
        }

        waiting.DropInDoubt(read);
        waiting.IsCommitting = true;
        return result;
    }

    async ValueTask<InterceptionResult> IDbTransactionInterceptor.TransactionCommittingAsync(
        DbTransaction transaction,
        TransactionEventData eventData,
        InterceptionResult result,
        CancellationToken cancellationToken
    )
    {
        ThrowIfInbox(transaction, "commit");
        if (WaitingPushes.Find(transaction) is not { Waiting: not [] } waiting) return result;
        if (await AbortedTransaction.BeforeAsync(transaction, cancellationToken).ConfigureAwait(false) is { } failure)
        {
            waiting.Aborted(failure);
            return result;
        }

        HashSet<WaitingPush> read = [];
        foreach (var (pushes, query) in Rows(waiting.ToRead(), transaction, eventData.Context))
        {
            try
            {
                Check(waiting, pushes, await query.ToListAsync(cancellationToken).ConfigureAwait(false), read);
            }
            catch (InvalidOperationException e) when (e.InnerException is null)
            {
                // As above.
            }
        }

        waiting.DropInDoubt(read);
        waiting.IsCommitting = true;
        return result;
    }

    void IDbTransactionInterceptor.TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        WaitingPushes.Find(transaction)?.Committed(eventData.Context, transaction);

    Task IDbTransactionInterceptor.TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken) =>
        WaitingPushes.Find(transaction)?.CommittedAsync(eventData.Context, transaction) ?? Task.CompletedTask;

    void IDbTransactionInterceptor.TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => CommitFailed(transaction, eventData.Exception);

    Task IDbTransactionInterceptor.TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken)
    {
        CommitFailed(transaction, eventData.Exception);
        return Task.CompletedTask;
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

    // One that is only disposed, or whose commit failed, is never reported as committed, so its events are forgotten with it.
    void IDbTransactionInterceptor.TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => WaitingPushes.Find(transaction)?.End();

    Task IDbTransactionInterceptor.TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken)
    {
        WaitingPushes.Find(transaction)?.End();
        return Task.CompletedTask;
    }

    void IDbTransactionInterceptor.CreatedSavepoint(DbTransaction transaction, TransactionEventData eventData) => WaitingPushes.Of(transaction).SavepointCreated();

    Task IDbTransactionInterceptor.CreatedSavepointAsync(DbTransaction transaction, TransactionEventData eventData, CancellationToken cancellationToken)
    {
        WaitingPushes.Of(transaction).SavepointCreated();
        return Task.CompletedTask;
    }

    void IDbTransactionInterceptor.ReleasedSavepoint(DbTransaction transaction, TransactionEventData eventData) => WaitingPushes.Of(transaction).SavepointReleased();

    Task IDbTransactionInterceptor.ReleasedSavepointAsync(DbTransaction transaction, TransactionEventData eventData, CancellationToken cancellationToken)
    {
        WaitingPushes.Of(transaction).SavepointReleased();
        return Task.CompletedTask;
    }

    void IDbTransactionInterceptor.RolledBackToSavepoint(DbTransaction transaction, TransactionEventData eventData) => WaitingPushes.Of(transaction).RolledBackToSavepoint();

    Task IDbTransactionInterceptor.RolledBackToSavepointAsync(DbTransaction transaction, TransactionEventData eventData, CancellationToken cancellationToken)
    {
        WaitingPushes.Of(transaction).RolledBackToSavepoint();
        return Task.CompletedTask;
    }

    // A pooled context goes back to its pool, to be another scope's.
    void IResettableService.ResetState() => _unsaved.Clear();

    Task IResettableService.ResetStateAsync(CancellationToken cancellationToken)
    {
        _unsaved.Clear();
        return Task.CompletedTask;
    }

    private static CommitInterceptor? Find(DbContext context) => ( (IInfrastructure<IServiceProvider>)context ).Instance.GetService<CommitInterceptor>();

    private static void ThrowIfOutsideInbox(DbConnection? connection, DbTransaction? transaction)
    {
        if (connection is null || !_inboxes.TryGetValue(connection, out var inbox) || transaction == inbox) return;
        throw new InvalidOperationException(
            "The inbox's transaction is gone, as its connection was lost or the handler of the received event ended it, so nothing the handler does with its DbContext can be saved with the event any more. The event is delivered again."
        );
    }

    private static void ThrowIfInbox(DbTransaction transaction, string what)
    {
        if (WaitingPushes.Find(transaction) is not { IsInbox: true }) return;
        throw new InvalidOperationException(
            $"The handler of a received event can't {what} the inbox's transaction, which records the event with the handler's changes. Answer Done to commit it, and Retry, Reject or an exception to roll it back; a savepoint undoes a part of it."
        );
    }

    /// <summary>
    ///     Notes which events that were saved before are written once more, as they were rolled back. Their number doesn't tell: SQLite gives the
    ///     one of a row that was rolled back to the next.
    /// </summary>
    private void Saving(DbContext? context)
    {
        if (context is null) return;
        foreach (var push in _unsaved)
        {
            if (push.IsSaved && context.Entry(push.Message!).State == EntityState.Added) push.Saving();
        }
    }

    /// <summary>Finds the events a save has written.</summary>
    /// <returns>Those whose save is their commit. The others wait for the transaction from now on.</returns>
    private IReadOnlyCollection<WaitingPush> Saved(DbContext? context)
    {
        if (context is null || _unsaved.Count == 0) return [];

        List<WaitingPush> saved = [];
        foreach (var push in _unsaved)
        {
            var entry = context.Entry(push.Message!);
            var sequence = entry.Property(message => message.Sequence);
            // A row that was saved but not accepted is still an addition, with the key of the database in place of a temporary one.
            var isSaved = entry.State switch
            {
                EntityState.Added => !sequence.IsTemporary,
                EntityState.Detached => false,
                // Saved before: it was accepted later, and this save didn't write it.
                EntityState.Unchanged or EntityState.Modified or EntityState.Deleted => !push.IsSaved,
                _ => false,
            };
            if (!isSaved) continue;
            push.Saved(sequence.CurrentValue);
            saved.Add(push);
        }

        var transaction = saved is [] ? null : CurrentTransaction(context);
        _unsaved.RemoveAll(push => push.IsSaved && ( transaction is null || context.Entry(push.Message!).State != EntityState.Added ));
        if (transaction is null) return saved;

        foreach (var push in saved) transaction.Add(push);
        return [];
    }

    /// <summary>The queries that say which rows of events in doubt are there.</summary>
    private static IEnumerable<(IReadOnlyList<WaitingPush> Pushes, IQueryable<Row> Query)> Rows(IReadOnlyList<WaitingPush> inDoubt, DbTransaction transaction, DbContext? committing)
    {
        // The context that saved a row can be gone, and then another of its type reads the same table.
        var readers = inDoubt
           .Select(push => (Push: push, Reader: push.Context is { } own && WaitingPushes.Uses(own, transaction) ? own : committing?.GetType() == push.ContextType ? committing : null))
           .Where(push => push.Reader is { })
           .GroupBy(push => push.Reader!, push => push.Push);
        foreach (var pushes in readers)
        {
            var keys = pushes.Select(push => push.Sequence).ToArray();
            yield return (
                [.. pushes],
                pushes.Key.Set<OutboxMessage>().IgnoreQueryFilters().AsNoTracking().Where(message => keys.Contains(message.Sequence)).Select(message => new Row(message.Sequence, message.EventId))
            );
        }
    }

    private static void Check(WaitingPushes waiting, IReadOnlyList<WaitingPush> pushes, List<Row> left, HashSet<WaitingPush> read)
    {
        read.UnionWith(pushes);
        waiting.Drop(pushes.Where(push => !left.Contains(new(push.Sequence, push.EventId))));
    }

    // An error the database answers a commit with means it was rolled back. Any other, such as a lost connection, says nothing.
    private static void CommitFailed(DbTransaction transaction, Exception exception)
    {
        if (WaitingPushes.Find(transaction) is not { IsCommitting: true } waiting) return;
        waiting.IsCommitting = false;
        if (IsAnswer(exception)) return;
        foreach (var push in waiting.Waiting) push.Logger.LogCommitUnknown(exception, push.EventType, push.EventId);
    }

    private static bool IsAnswer(Exception? exception)
    {
        for (; exception is { }; exception = exception.InnerException)
        {
            if (exception is DbException { SqlState: { } }) return true;
        }

        return false;
    }

    /// <summary>
    ///     What tells the row of an event. The number alone doesn't: SQLite gives the one of a row that was rolled back to a savepoint to the next.
    /// </summary>
    private readonly record struct Row(long Sequence, string EventId);

    private sealed class Kept(DbConnection connection) : IDisposable
    {
        public void Dispose() => _inboxes.Remove(connection);
    }
}
