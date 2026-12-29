using System.Collections.Concurrent;
using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Transactions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The events that wait for one transaction. It belongs to the transaction and not to a context, as several contexts can share one, and the
///     one that saved an event can be gone when another commits.
/// </summary>
internal sealed class WaitingPushes
{
    private static readonly ConditionalWeakTable<DbTransaction, WaitingPushes> _transactions = [];
    private static readonly ConcurrentDictionary<string, WaitingPushes> _ambient = [];

    private readonly Lock _lock = new();
    // Each event with its place among those that were added.
    private readonly Dictionary<WaitingPush, int> _waiting = [];
    // The last place that was taken when each savepoint was made. Entity Framework Core doesn't say which of them a rollback or a release means.
    private readonly Stack<int> _savepoints = [];
    private readonly HashSet<WaitingPush> _inDoubt = [];
    private readonly List<WeakReference<DbContext?>> _users = [];
    private int _added;

    /// <summary>Whether a context that reports its commit began it. If not, something else may commit it.</summary>
    public bool IsObserved { get; private init; }

    public bool HasEnded { get; private set; }

    /// <summary>Whether everything was checked that can be, and the transaction is being committed now.</summary>
    public bool IsCommitting { get; set; }

    /// <summary>Whether the database rolls it back although it says it is committed.</summary>
    public bool IsAborted { get; set; }

    /// <summary>
    ///     Whether an inbox began it and the handler is running, which must not end it: what the handler saved until then would be committed
    ///     without the rest, and what it saves later without the event's row.
    /// </summary>
    public bool IsInbox { get; set; }

    /// <summary>Whether an inbox waits for <see cref="Answer" />, even when no event does.</summary>
    public bool IsAsked { get; set; }

    /// <summary>What became of the transaction when its commit returned.</summary>
    public CommitAnswer Answer { get; private set; } = CommitAnswer.Unknown;

    /// <summary>
    ///     A context began a transaction, so nothing waits for it yet. Npgsql uses the object of a transaction again for the next one on the same
    ///     connection, whichever scope that is in, so what waited for one that was never committed has to go.
    /// </summary>
    public static void Began(DbTransaction transaction, DbContext? context) => _transactions.AddOrUpdate(transaction, new() { IsObserved = true, _users = { new(context) } });

    /// <summary>
    ///     A context uses a transaction something else began. It is one that is known already only when the context that began it still uses it,
    ///     or any other when none did; otherwise the object is that of a new transaction.
    /// </summary>
    public static void Used(DbTransaction transaction, DbContext? context)
    {
        if (Find(transaction) is not { HasEnded: false } known || !known.IsUsed(context, transaction))
        {
            _transactions.AddOrUpdate(transaction, new() { _users = { new(context) } });
            return;
        }

        lock (known._lock)
        {
            known._users.Add(new(context));
            // When the driver began it, it can be the next one even then, if it ended the one before and that context wasn't told.
            if (!known.IsObserved) known._inDoubt.UnionWith(known._waiting.Keys);
        }
    }

    /// <summary>Whether a context uses a transaction now.</summary>
    public static bool Uses(DbContext context, DbTransaction transaction)
    {
        try
        {
            return context.Database.CurrentTransaction?.GetDbTransaction() == transaction;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    /// <summary>The events that wait for a transaction of the database.</summary>
    public static WaitingPushes Of(DbTransaction transaction) => _transactions.GetOrCreateValue(transaction);

    /// <summary>The events that wait for a transaction of the database, if there are any.</summary>
    public static WaitingPushes? Find(DbTransaction transaction) => _transactions.TryGetValue(transaction, out var pushes) ? pushes : null;

    /// <summary>The events that wait for a <see cref="TransactionScope" />, or for a transaction the application enlisted its connection in.</summary>
    public static WaitingPushes Of(Transaction transaction)
    {
        // The same transaction can be several objects.
        var id = transaction.TransactionInformation.LocalIdentifier;
        if (_ambient.TryGetValue(id, out var existing)) return existing;

        var created = new WaitingPushes { IsObserved = true };
        if (_ambient.GetOrAdd(id, created) is var added && added != created) return added;

        transaction.TransactionCompleted += (_, completed) =>
        {
            _ambient.TryRemove(id, out var _);
            var pushes = created.End();
            var status = completed.Transaction?.TransactionInformation.Status;
            if (status == TransactionStatus.InDoubt)
            {
                foreach (var push in pushes) push.Logger.LogCommitUnknown(null, push.EventType, push.EventId);
            }

            if (status != TransactionStatus.Committed) return;
            if (created.IsAborted)
            {
                foreach (var push in pushes) push.Logger.LogNothingCommitted(null, push.EventType, push.EventId);
                return;
            }

            // The transaction that has ended can still be the ambient one here, and a push must not try to join it.
            using var suppressed = ExecutionContext.IsFlowSuppressed() ? default(AsyncFlowControl?) : ExecutionContext.SuppressFlow();
            Report(pushes);
        };
        try
        {
            // Asked before the others commit, and not one of them, so a transaction of one connection still commits in one step.
            transaction.EnlistVolatile(new AbortedTransaction(created), EnlistmentOptions.EnlistDuringPrepareRequired);
        }
        catch (Exception e) when (e is TransactionException or InvalidOperationException)
        {
            // It is over already, or about to be.
        }

        return created;
    }

    /// <summary>
    ///     The commit returned without an error. Asks whether it kept anything, if somebody waits for it, and reports it if it did.
    /// </summary>
    public void Committed(DbContext? context, DbTransaction transaction)
    {
        var pushes = End();
        if (pushes.Count == 0 && !IsAsked) return;
        Answer = AbortedTransaction.After(context, transaction);
        Report(Kept(pushes));
    }

    /// <inheritdoc cref="Committed" />
    public async Task CommittedAsync(DbContext? context, DbTransaction transaction)
    {
        var pushes = End();
        if (pushes.Count == 0 && !IsAsked) return;
        Answer = await AbortedTransaction.AfterAsync(context, transaction).ConfigureAwait(false);
        await ReportAsync(Kept(pushes)).ConfigureAwait(false);
    }

    /// <summary>Nothing of the transaction will be committed, whatever its commit says.</summary>
    public void Aborted(Exception failure)
    {
        foreach (var push in End()) push.Logger.LogNothingCommitted(failure, push.EventType, push.EventId);
    }

    /// <summary>Reports the commit of events from code that can't wait asynchronously.</summary>
    public static void Report(IReadOnlyCollection<WaitingPush> pushes)
    {
        // On another thread, as a pusher may need the one that would be waiting here.
        if (pushes.Count > 0) Task.Run(() => ReportAsync(pushes)).GetAwaiter().GetResult();
    }

    /// <summary>Reports the commit of events, in the order they were published.</summary>
    public static async Task ReportAsync(IReadOnlyCollection<WaitingPush> pushes)
    {
        if (pushes.Count == 0) return;
        await EventCommit.AllCommittedAsync(pushes.OrderBy(push => push.Order).Select(push => push.Report())).ConfigureAwait(false);
    }

    public void Add(WaitingPush push)
    {
        lock (_lock)
        {
            // Saved again in the same transaction, after a rollback to a savepoint took its first row.
            _inDoubt.Remove(push);
            // Its number was another's, whose row is gone then: SQLite gives it out again after a rollback to a savepoint. That row can't be looked for.
            foreach (var undone in _waiting.Keys.Where(other => other != push && push.Message is { } && other.Message is { } && other.ContextType == push.ContextType && other.Sequence == push.Sequence).ToArray())
            {
                _waiting.Remove(undone);
                _inDoubt.Remove(undone);
            }

            _waiting[push] = ++_added;
            push.Transaction = this;
        }
    }

    public void SavepointCreated()
    {
        lock (_lock) _savepoints.Push(_added);
    }

    public void SavepointReleased()
    {
        lock (_lock) _savepoints.TryPop(out _);
    }

    /// <summary>A rollback to some savepoint, so what was added since the first one may be gone.</summary>
    public void RolledBackToSavepoint()
    {
        lock (_lock)
        {
            var first = _savepoints.Count == 0 ? 0 : _savepoints.Last();
            _inDoubt.UnionWith(_waiting.Where(waiting => waiting.Value > first).Select(waiting => waiting.Key));
        }
    }

    /// <summary>The events that wait now.</summary>
    public IReadOnlyList<WaitingPush> Waiting
    {
        get
        {
            lock (_lock) return [.. _waiting.Keys];
        }
    }

    /// <summary>
    ///     The events that may have been undone without anyone saying so, but have a row that tells. The others aren't read, as reading the table
    ///     is a conflict between serializable transactions.
    /// </summary>
    public IReadOnlyList<WaitingPush> ToRead()
    {
        lock (_lock) return [.. _waiting.Keys.Where(push => push.Message is { } && _inDoubt.Contains(push))];
    }

    /// <summary>Events that were undone, so they don't wait any more.</summary>
    public void Drop(IEnumerable<WaitingPush> undone)
    {
        lock (_lock)
        {
            foreach (var push in undone) _waiting.Remove(push);
        }
    }

    /// <summary>
    ///     Drops the events that may have been undone without anything that says so: they have no row, or none that could be read.
    /// </summary>
    /// <param name="read">The events whose row was read, which are in no doubt.</param>
    public void DropInDoubt(IReadOnlySet<WaitingPush> read)
    {
        WaitingPush[] inDoubt;
        lock (_lock)
        {
            inDoubt = [.. _waiting.Keys.Where(push => !read.Contains(push) && _inDoubt.Contains(push))];
            foreach (var push in inDoubt) _waiting.Remove(push);
        }

        foreach (var push in inDoubt) push.Logger.LogInDoubt(push.EventType, push.EventId);
    }

    /// <summary>The transaction is over. What becomes of the events that waited for it is the caller's to say.</summary>
    public IReadOnlyList<WaitingPush> End()
    {
        lock (_lock)
        {
            HasEnded = true;
            WaitingPush[] waiting = [.. _waiting.Keys];
            _waiting.Clear();
            return waiting;
        }
    }

    private IReadOnlyList<WaitingPush> Kept(IReadOnlyList<WaitingPush> pushes)
    {
        if (Answer == CommitAnswer.Kept) return pushes;
        foreach (var push in pushes)
        {
            if (Answer == CommitAnswer.Nothing) push.Logger.LogNothingCommitted(null, push.EventType, push.EventId);
            else push.Logger.LogCommitUnknown(null, push.EventType, push.EventId);
        }

        return [];
    }

    private bool IsUsed(DbContext? besides, DbTransaction transaction)
    {
        lock (_lock)
        {
            return ( IsObserved ? _users.Take(1) : _users ).Any(user => user.TryGetTarget(out var other) && other != besides && Uses(other, transaction));
        }
    }
}
