using System.Data.Common;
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
///     own, among Entity Framework Core's services for it, where it comes before the interceptors an application adds.
/// </summary>
internal sealed class CommitInterceptor : ISaveChangesInterceptor, IDbTransactionInterceptor, IDbCommandInterceptor, IResettableService
{
    // PostgreSQL's in_failed_sql_transaction.
    private const string TransactionAborted = "25P02";

    // Published, and not saved yet. An event saved with acceptAllChangesOnSuccess: false stays, as it is saved again when its transaction fails.
    private readonly List<WaitingPush> _unsaved = [];

    /// <summary>The one of a context.</summary>
    /// <exception cref="InvalidOperationException">The context was made without the application's services, so nothing says when it commits.</exception>
    public static CommitInterceptor Of(DbContext context) =>
        ( (IInfrastructure<IServiceProvider>)context ).Instance.GetService<CommitInterceptor>()
     ?? throw new InvalidOperationException(
            $"{context.GetType()} was not configured by the application's services, so nothing says when its changes are committed and an event can be pushed to clients; register it with AddDbContext, under its own type."
        );

    /// <summary>The transaction that is open now, of the context or around it, or null.</summary>
    public static WaitingPushes? CurrentTransaction(DbContext context)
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

    void ISaveChangesInterceptor.SaveChangesFailed(DbContextErrorEventData eventData) => StatementFailed(eventData.Context, eventData.Exception);

    Task ISaveChangesInterceptor.SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken)
    {
        StatementFailed(eventData.Context, eventData.Exception);
        return Task.CompletedTask;
    }

    void ISaveChangesInterceptor.SaveChangesCanceled(DbContextEventData eventData) => StatementFailed(eventData.Context);

    Task ISaveChangesInterceptor.SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken)
    {
        StatementFailed(eventData.Context);
        return Task.CompletedTask;
    }

    void IDbCommandInterceptor.CommandFailed(DbCommand command, CommandErrorEventData eventData) => StatementFailed(eventData.Context, eventData.Exception);

    Task IDbCommandInterceptor.CommandFailedAsync(DbCommand command, CommandErrorEventData eventData, CancellationToken cancellationToken)
    {
        StatementFailed(eventData.Context, eventData.Exception);
        return Task.CompletedTask;
    }

    void IDbCommandInterceptor.CommandCanceled(DbCommand command, CommandEndEventData eventData) => StatementFailed(eventData.Context);

    Task IDbCommandInterceptor.CommandCanceledAsync(DbCommand command, CommandEndEventData eventData, CancellationToken cancellationToken)
    {
        StatementFailed(eventData.Context);
        return Task.CompletedTask;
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
        if (WaitingPushes.Find(transaction) is not { } waiting) return result;
        HashSet<WaitingPush> read = [];
        try
        {
            foreach (var (pushes, query) in Rows(waiting.Waiting, transaction, eventData.Context)) Check(waiting, pushes, [.. query], read);
        }
        catch (DbException e) when (e.SqlState == TransactionAborted)
        {
            waiting.End();
            return result;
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
        if (WaitingPushes.Find(transaction) is not { } waiting) return result;
        HashSet<WaitingPush> read = [];
        try
        {
            foreach (var (pushes, query) in Rows(waiting.Waiting, transaction, eventData.Context))
            {
                Check(waiting, pushes, await query.ToListAsync(cancellationToken).ConfigureAwait(false), read);
            }
        }
        catch (DbException e) when (e.SqlState == TransactionAborted)
        {
            waiting.End();
            return result;
        }

        waiting.DropInDoubt(read);
        waiting.IsCommitting = true;
        return result;
    }

    void IDbTransactionInterceptor.TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        WaitingPushes.Report(WaitingPushes.Find(transaction)?.End() ?? []);

    Task IDbTransactionInterceptor.TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken) =>
        WaitingPushes.ReportAsync(WaitingPushes.Find(transaction)?.End() ?? []);

    void IDbTransactionInterceptor.TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => CommitFailed(transaction, eventData.Exception);

    Task IDbTransactionInterceptor.TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken)
    {
        CommitFailed(transaction, eventData.Exception);
        return Task.CompletedTask;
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
                // Saved before: either it was accepted later, in a save that didn't write it, or that row was rolled back and this is another.
                EntityState.Unchanged or EntityState.Modified or EntityState.Deleted => !push.IsSaved || push.Sequence != sequence.CurrentValue,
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

    /// <summary>
    ///     The queries that say which rows of the waiting events are there. One is run even for events without a row: it is refused when the
    ///     transaction was aborted, which its commit doesn't say.
    /// </summary>
    private static IEnumerable<(IReadOnlyList<WaitingPush> Pushes, IQueryable<long> Query)> Rows(IReadOnlyList<WaitingPush> waiting, DbTransaction transaction, DbContext? committing)
    {
        if (waiting is []) yield break;
        if (committing?.Model.FindEntityType(typeof(OutboxMessage)) is null) committing = null;

        // The context that saved a row can be gone, and then another of its type reads the same table.
        var readers = waiting
           .Select(push => (Push: push, Reader: push.Context is { } own && WaitingPushes.Uses(own, transaction) ? own : committing?.GetType() == push.ContextType ? committing : null))
           .Where(push => push.Reader is { })
           .ToLookup(push => push.Reader!, push => push.Push);
        foreach (var pushes in readers) yield return Query(pushes.Key, [.. pushes.Where(push => push.Message is { })]);
        if (readers.Count == 0 && committing is { }) yield return Query(committing, []);

        static (IReadOnlyList<WaitingPush> Pushes, IQueryable<long> Query) Query(DbContext context, WaitingPush[] pushes)
        {
            var keys = Array.ConvertAll(pushes, push => push.Sequence);
            return (pushes, context.Set<OutboxMessage>().IgnoreQueryFilters().AsNoTracking().Where(message => keys.Contains(message.Sequence)).Select(message => message.Sequence));
        }
    }

    private static void Check(WaitingPushes waiting, IReadOnlyList<WaitingPush> pushes, List<long> left, HashSet<WaitingPush> read)
    {
        read.UnionWith(pushes);
        waiting.Drop(pushes.Where(push => !left.Contains(push.Sequence)));
    }

    // An error the database answers a commit with means it was rolled back. Any other, such as a lost connection, says nothing.
    private static void CommitFailed(DbTransaction transaction, Exception exception)
    {
        if (WaitingPushes.Find(transaction) is not { IsCommitting: true } waiting) return;
        waiting.IsCommitting = false;
        if (IsAnswer(exception)) return;
        foreach (var push in waiting.Waiting) push.Logger.LogCommitUnknown(exception, push.EventType, push.EventId);
    }

    // A transaction of the database is asked before its commit. Without an exception the statement was cancelled.
    private static void StatementFailed(DbContext? context, Exception? exception = null)
    {
        if (context is null || ( exception is { } && !IsAnswer(exception) ) || context.Database.CurrentTransaction is { }) return;
        if (CurrentTransaction(context) is { } scope) scope.MayBeAborted = true;
    }

    private static bool IsAnswer(Exception? exception)
    {
        for (; exception is { }; exception = exception.InnerException)
        {
            if (exception is DbException { SqlState: { } }) return true;
        }

        return false;
    }
}
