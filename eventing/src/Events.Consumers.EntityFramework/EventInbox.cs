using System.Data;
using System.Data.Common;
using System.Runtime.ExceptionServices;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     The inbox of a DbContext, for one event of one subscription: it begins a transaction, writes the event's row and runs the handler, whose
///     changes to the same context are committed with the row or not at all.
/// </summary>
/// <remarks>
///     <para>
///         The row is written before the handler runs. Of two copies that are delivered at once the second waits on the key of the first one's
///         row until that is committed or rolled back. Only a handler whose connection was lost can still run beside the next one, and nothing it
///         does with its context is saved.
///     </para>
///     <para>
///         Whether an event was handled is read before the transaction begins, and never in it: serializable transactions that read the table and
///         write to it make each other fail.
///     </para>
/// </remarks>
internal sealed class EventInbox<TContext, TRequest>(
    IServiceProvider services,
    InboxScope<TContext> scope,
    string subscription,
    string eventName,
    IOptions<InboxOptions> options,
    ILogger<EventInbox<TContext, TRequest>> logger
) : IEventInbox<TRequest>
    where TContext : DbContext
{
    private const string Savepoint = "LaunchPadInbox";

    public string Subscription => subscription;

    public async ValueTask<Outcome> HandleAsync(IReceivedEvent received, Func<CancellationToken, ValueTask<Outcome>> handler, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(received);

        // Not a parameter: an inbox is made for every subscription of the event, and the others can have another context.
        var context = services.GetRequiredService<TContext>();
        // The application can have no background service that checked it when it started.
        InboxStore<TContext>.ThrowIfNotRelational(context);
        if (!InboxInterceptor.IsIn(context))
        {
            throw new InvalidOperationException(
                $"{typeof(TContext)} was not configured by the application's services, so it can't keep the inbox of {subscription}; register it with AddDbContext, under its own type."
            );
        }

        InboxScope<TContext>.ThrowIfTransient(context, services);
        if (scope.HasFailed)
        {
            throw new InvalidOperationException(
                $"{eventName} ({received.Id}) can't be handled in a scope where the handler of an event failed: its {typeof(TContext).Name} still tracks what was rolled back. The broker delivers an event again, in a scope of its own; a behavior that tries again has to leave requests that implement IReceivedEvent alone."
            );
        }

        if (HasTransaction(context))
        {
            throw new InvalidOperationException(
                $"{eventName} ({received.Id}) can't be recorded in the inbox of {typeof(TContext)}: a transaction was begun before the inbox ran, and only the inbox can decide about it. A behavior that begins one has to leave requests that implement IReceivedEvent alone."
            );
        }

        await services.GetRequiredService<EventsDatabase<TContext>>().EnsureAsync(cancellationToken).ConfigureAwait(false);
        var message = InboxMessage.Create(subscription, eventName, received.Source, received.Id, services.GetRequiredService<TimeProvider>().GetUtcNow());
        if (await IsHandledAsync(context, message, cancellationToken).ConfigureAwait(false)) return Repeated(received);

        // A context that retries on failure takes a transaction only as a whole. It tries again until the handler has begun and never after that:
        // the handler would find its services, and the entities its context tracks, as the failed attempt left them. The broker delivers the
        // event again, to a scope of its own.
        var attempt = await context.Database.CreateExecutionStrategy()
                                   .ExecuteAsync(token => HandleAsync(context, message, handler, token), cancellationToken)
                                   .ConfigureAwait(false);
        attempt.Failure?.Throw();
        return attempt.IsRepeated ? Repeated(received) : attempt.Outcome;
    }

    private async Task<Attempt> HandleAsync(TContext context, InboxMessage message, Func<CancellationToken, ValueTask<Outcome>> handler, CancellationToken cancellationToken)
    {
        var isolation = options.Value.IsolationLevel is var level and not IsolationLevel.Unspecified ? level : IsolationLevel.ReadCommitted;
        // Or it is back in its pool when the transaction ends, and can't be asked or reset any more.
        await context.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await HandleAsync(context, isolation, message, handler, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // The connection can keep the level for the queries that get it next.
            if (isolation != IsolationLevel.ReadCommitted) await ResetAsync(context).ConfigureAwait(false);
            await context.Database.CloseConnectionAsync().ConfigureAwait(false);
        }
    }

    private async Task<Attempt> HandleAsync(
        TContext context,
        IsolationLevel isolation,
        InboxMessage message,
        Func<CancellationToken, ValueTask<Outcome>> handler,
        CancellationToken cancellationToken
    )
    {
        // Disposing it rolls back what isn't committed.
        var transaction = await context.Database.BeginTransactionAsync(isolation, cancellationToken).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            if (!await TryRecordAsync(context, transaction, message, cancellationToken).ConfigureAwait(false)) return new() { IsRepeated = true };

            // It is there for as long as this transaction is. MySQL ends a transaction for a deadlock, and its driver doesn't notice: what the handler
            // does then is committed at once, each statement by itself, and without the event's row.
            var hasSavepoint = transaction.SupportsSavepoints;
            if (hasSavepoint) await transaction.CreateSavepointAsync(Savepoint, cancellationToken).ConfigureAwait(false);

            try
            {
                scope.HasFailed = true;
                var outcome = await HandleAsync(context, transaction, hasSavepoint, handler, cancellationToken).ConfigureAwait(false);
                scope.HasFailed = outcome.Value is not Done;
                return new() { Outcome = outcome };
            }
            catch (Exception e)
            {
                return new() { Failure = ExceptionDispatchInfo.Capture(e) };
            }
        }
    }

    private static async Task<Outcome> HandleAsync(
        TContext context,
        IDbContextTransaction transaction,
        bool hasSavepoint,
        Func<CancellationToken, ValueTask<Outcome>> handler,
        CancellationToken cancellationToken
    )
    {
        var database = transaction.GetDbTransaction();
        Outcome outcome;
        using (InboxInterceptor.KeepIn(context.Database.GetDbConnection(), database)) outcome = await handler(cancellationToken).ConfigureAwait(false);

        // These are answers and not exceptions, but the event is delivered again, or was not handled.
        if (outcome.Value is not Done) return outcome;

        // A database can end it for some errors, as SQL Server does, and Entity Framework Core doesn't notice.
        if (context.Database.CurrentTransaction != transaction || database.Connection is null) throw Ended(null);

        try
        {
            // Without savepoints a statement tells as much as can be told.
            if (hasSavepoint) await transaction.ReleaseSavepointAsync(Savepoint, CancellationToken.None).ConfigureAwait(false);
            else if (await AbortedTransaction.BeforeAsync(database, CancellationToken.None).ConfigureAwait(false) is { } refusal) throw Aborted(refusal);
        }
        catch (DbException e) when (AbortedTransaction.IsRefusal(e))
        {
            throw Aborted(e);
        }
        // The savepoint is gone. SQLite's driver says it with an exception that isn't the database's.
        catch (Exception e) when (e is DbException || ( e is InvalidOperationException && e.InnerException is null ))
        {
            throw Ended(e);
        }

        if (context.ChangeTracker.HasChanges())
        {
            throw new InvalidOperationException(
                "The handler answered Done, but left changes in its DbContext that were not saved, and recorded as handled the event would never be delivered again to save them. Call SaveChangesAsync in the handler, or in a behavior in Keryx's Transaction phase, which the inbox runs around; after a save that failed, or to leave changes out, call ChangeTracker.Clear(), and after SaveChanges(acceptAllChangesOnSuccess: false) ChangeTracker.AcceptAllChanges()."
            );
        }

        // The work is done: it is kept even when the caller can't wait any longer. If the connection is lost now, the next delivery finds out
        // whether it was committed.
        await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
        switch (await AbortedTransaction.AfterAsync(context, database).ConfigureAwait(false))
        {
            case CommitAnswer.Kept:
                return outcome;
            case CommitAnswer.Nothing:
                // Whoever opened it: the event's row is locked until then, and the next delivery would wait for it.
                await context.Database.GetDbConnection().CloseAsync().ConfigureAwait(false);
                throw new InvalidOperationException(
                    "The handler answered Done, but a statement began a transaction of its own inside the inbox's and left it open, so the database committed nothing, and none of the handler's changes were saved. A stored procedure does that when it times out between its BEGIN TRANSACTION and its COMMIT; let the exception through."
                );
            case CommitAnswer.Unknown:
            default:
                throw new InvalidOperationException(
                    "The handler answered Done, but the connection was lost when its changes were committed, so nothing says whether they were. The event is delivered again, and skipped if they were."
                );
        }
    }

    /// <summary>Whether a transaction is open, of the context or around it.</summary>
    private static bool HasTransaction(TContext context)
    {
        if (context.Database.CurrentTransaction is { }) return true;
        // What Entity Framework Core looks at before it begins a transaction for a save.
        if (context.Database.GetService<IDbContextTransactionManager>() is not ITransactionEnlistmentManager manager) return false;
        try
        {
            return ( manager.EnlistedTransaction ?? manager.CurrentAmbientTransaction ) is { };
        }
        // After TransactionScope.Complete() nothing says any more which one it is.
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static InvalidOperationException Aborted(Exception reason) =>
        new(
            "The handler answered Done, but a statement failed in the inbox's transaction, after which the database commits nothing of it, as PostgreSQL does, so none of the handler's changes were saved. A handler that goes on after a failed statement has to make a savepoint before it (Database.CurrentTransaction.CreateSavepointAsync) and roll back to that.",
            reason
        );

    private static InvalidOperationException Ended(Exception? reason) =>
        new(
            "The handler answered Done, but the connection was lost, or a statement that failed or the handler itself ended the inbox's transaction or gave its DbContext another, so the event can't be recorded with its changes. A received event's handler leaves the transaction to the inbox.",
            reason
        );

    private static async Task ResetAsync(TContext context)
    {
        try
        {
            await context.ResetIsolationAsync(CancellationToken.None).ConfigureAwait(false);
        }
        // The connection was lost, and its level with it. What the transaction ended with is what counts.
        catch (Exception e) when (e is DbException or InvalidOperationException) { }
    }

    /// <summary>Writes the row of the event, and waits for another copy that is being handled.</summary>
    /// <returns>Whether it is written; false when the event was handled in the meantime, and the transaction is rolled back.</returns>
    private static async Task<bool> TryRecordAsync(TContext context, IDbContextTransaction transaction, InboxMessage message, CancellationToken cancellationToken)
    {
        var savepoints = context.Database.AutoSavepointsEnabled;
        // For what this method calls, and not for the handler, which runs after it.
        RecordingLoggerFactory.Begin();
        try
        {
            // There is nothing before the row to go back to.
            context.Database.AutoSavepointsEnabled = false;
            Fit(context.Add(message));
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException)
        {
            await RollBackAsync(transaction).ConfigureAwait(false);
            // It wasn't the other copy's row that this failed for.
            if (!await IsHandledAsync(context, message, cancellationToken).ConfigureAwait(false)) throw;
            return false;
        }
        finally
        {
            context.Database.AutoSavepointsEnabled = savepoints;
            // The handler's own saves have nothing to do with it.
            context.Entry(message).State = EntityState.Detached;
        }
    }

    private static async Task RollBackAsync(IDbContextTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        // The connection was lost, and the transaction with it. The exception that says so is the one to throw.
        catch (Exception)
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Cuts what is only there to be read to the length the application's model gives its columns. The key has all of it.</summary>
    private static void Fit(EntityEntry<InboxMessage> entry)
    {
        foreach (var property in entry.Properties)
        {
            if (property.CurrentValue is string text) property.CurrentValue = property.Metadata.Fit(text);
        }
    }

    private static Task<bool> IsHandledAsync(TContext context, InboxMessage message, CancellationToken cancellationToken)
    {
        var key = message.Key;
        return context.ReadCommittedAsync(
            (_, token) => context.Set<InboxMessage>().IgnoreQueryFilters().AsNoTracking().AnyAsync(handled => handled.Key == key, token),
            cancellationToken
        );
    }

    private Outcome Repeated(IReceivedEvent received)
    {
        ReceivingInstrumentation.SetRepeated(System.Diagnostics.Activity.Current);
        ReceivingInstrumentation.RecordRepeat(eventName, subscription);
        logger.LogRepeated(eventName, received.Id, received.Source, subscription);
        return new Done();
    }

    private readonly record struct Attempt
    {
        public Outcome Outcome { get; init; }

        public bool IsRepeated { get; init; }

        public ExceptionDispatchInfo? Failure { get; init; }
    }
}

/// <summary>What the inboxes of a DbContext know about the scope they share with a handler.</summary>
internal sealed class InboxScope<TContext>
    where TContext : DbContext
{
    /// <summary>Whether a handler has begun that didn't end with a commit.</summary>
    public bool HasFailed { get; set; }

    /// <summary>Checks that a scope has one context, which the inbox and the handler share.</summary>
    public static void ThrowIfTransient(TContext context, IServiceProvider services)
    {
        if (ReferenceEquals(context, services.GetRequiredService<TContext>())) return;
        throw new InvalidOperationException(
            $"{typeof(TContext)} is registered as transient, so the handler of a received event would save its changes with another one than the inbox's, outside of its transaction; register it as scoped, as AddDbContext does by default."
        );
    }
}

internal static partial class Log
{
    [LoggerMessage(LogLevel.Information, "{EventName} ({CloudEventId} of {Source}) from {Subscription} was handled before, so this delivery is skipped")]
    public static partial void LogRepeated(this ILogger logger, string eventName, string cloudEventId, string? source, string subscription);
}
