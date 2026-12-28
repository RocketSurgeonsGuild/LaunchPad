using System.Data.Common;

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
internal sealed class CommitInterceptor : ISaveChangesInterceptor, IDbTransactionInterceptor, IResettableService
{
    // Published, and not saved yet. An event saved with acceptAllChangesOnSuccess: false stays, as it is saved again when its transaction fails.
    private readonly List<WaitingPush> _unsaved = [];

    /// <summary>The one of a context.</summary>
    /// <exception cref="InvalidOperationException">The context was made without the application's services, so nothing says when it commits.</exception>
    public static CommitInterceptor Of(DbContext context) =>
        ( (IInfrastructure<IServiceProvider>)context ).Instance.GetService<CommitInterceptor>()
     ?? throw new InvalidOperationException(
            $"{context.GetType()} was not configured by the application's services, so nothing says when its changes are committed and an event can be pushed to clients; register it with AddDbContext."
        );

    /// <summary>The transaction that is open now, of the context or around it, or null.</summary>
    public static WaitingPushes? CurrentTransaction(DbContext context)
    {
        var database = context.Database;
        if (database.CurrentTransaction is { } transaction) return WaitingPushes.Of(transaction.GetDbTransaction());

        // What Entity Framework Core looks at before it begins a transaction for a save.
        return database.GetService<IDbContextTransactionManager>() is ITransactionEnlistmentManager manager
            && ( manager.EnlistedTransaction ?? manager.CurrentAmbientTransaction ) is { } ambient
                ? WaitingPushes.Of(ambient)
                : null;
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
        foreach (var rows in Rows(waiting.TakeInDoubt(), transaction)) KeepSaved(waiting, rows, [.. rows.Query]);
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
        foreach (var rows in Rows(waiting.TakeInDoubt(), transaction)) KeepSaved(waiting, rows, await rows.Query.ToListAsync(cancellationToken).ConfigureAwait(false));
        return result;
    }

    void IDbTransactionInterceptor.TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData) =>
        WaitingPushes.Report(WaitingPushes.Find(transaction)?.End() ?? []);

    Task IDbTransactionInterceptor.TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken) =>
        WaitingPushes.ReportAsync(WaitingPushes.Find(transaction)?.End() ?? []);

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
                // Saved before: it was accepted later, in a save that didn't write it.
                _ => !push.IsSaved,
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
    ///     The queries that say which rows of events in doubt are there. An event without a row, or whose context doesn't use the
    ///     transaction any more, has nothing that says it, so it isn't pushed.
    /// </summary>
    private static IEnumerable<(IReadOnlyList<WaitingPush> Pushes, IQueryable<long> Query)> Rows(IReadOnlyList<WaitingPush> inDoubt, DbTransaction transaction)
    {
        foreach (var pushes in inDoubt.Where(push => push.Context is { } context && WaitingPushes.Uses(context, transaction)).GroupBy(push => push.Context!))
        {
            var keys = pushes.Select(push => push.Sequence).ToArray();
            yield return (
                [.. pushes],
                pushes.Key.Set<OutboxMessage>().IgnoreQueryFilters().AsNoTracking().Where(message => keys.Contains(message.Sequence)).Select(message => message.Sequence)
            );
        }
    }

    private static void KeepSaved(WaitingPushes waiting, (IReadOnlyList<WaitingPush> Pushes, IQueryable<long> Query) rows, List<long> left)
    {
        foreach (var push in rows.Pushes.Where(push => left.Contains(push.Sequence))) waiting.Add(push);
    }
}
