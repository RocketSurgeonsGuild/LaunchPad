using System.Data.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Checks that the outbox and the inbox can use the database of a context, by doing what they count on: one transaction writes a row, and a
///     query beside it must neither see the row nor wait for it. It asks no database by its name, so it holds for those nobody has tried,
///     which it only warns about.
/// </summary>
/// <remarks>
///     It is checked when the application starts, which doesn't fail because the database can't be reached or has no tables yet. Then it is checked
///     before the outbox or the inbox is used.
/// </remarks>
internal sealed class EventsDatabase<TContext>(IServiceScopeFactory scopes, IOptions<EventsDatabaseOptions> options, ILogger<EventsDatabase<TContext>> logger)
    where TContext : DbContext
{
    // A client that retries on failure would have the application wait for minutes.
    private static readonly TimeSpan _longest = TimeSpan.FromSeconds(15);

    // A row that is read by its key takes a millisecond. A busy machine can take as long as this once, but not each time. Only the read that must
    // not wait has this limit: the first query of an application can take longer, and says nothing about the database.
    private const int LongestRead = 2;
    private const int Attempts = 3;

    private readonly Lock _lock = new();
    private Task<string?>? _running;
    private volatile bool _isChecked = !options.Value.CheckIsolation;
    private volatile bool _isUnreachable;
    private string? _provider;

    /// <summary>Checks it when the application starts, if the database can be reached.</summary>
    /// <exception cref="InvalidOperationException">The outbox and the inbox can't use it.</exception>
    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        // The outbox and the inbox of a context both ask, and one of them has waited long enough.
        if (_isUnreachable) return;
        string? refusal;
        try
        {
            refusal = await CheckAsync(cancellationToken).ConfigureAwait(false);
        }
        // Whatever the client says of a database that isn't there yet, or has no tables.
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _isUnreachable = true;
            return;
        }

        if (refusal is { }) throw new InvalidOperationException(refusal);
    }

    /// <summary>Checks it if that is still to be done.</summary>
    /// <exception cref="InvalidOperationException">The outbox and the inbox can't use it.</exception>
    public async Task EnsureAsync(CancellationToken cancellationToken)
    {
        if (await CheckAsync(cancellationToken).ConfigureAwait(false) is { } refusal) throw new InvalidOperationException(refusal);
    }

    // Everyone who needs it now waits for the same check, which belongs to none of them.
    private Task<string?> CheckAsync(CancellationToken cancellationToken)
    {
        if (_isChecked) return Task.FromResult<string?>(null);
        lock (_lock)
        {
            // It may have passed since the line above.
            if (_isChecked) return Task.FromResult<string?>(null);
            if (_running is null or { IsCompleted: true })
            {
                // Neither in the transaction nor in the retry of whoever asks first.
                using var suppressed = ExecutionContext.IsFlowSuppressed() ? default(AsyncFlowControl?) : ExecutionContext.SuppressFlow();
                _running = Task.Run(RunAsync, CancellationToken.None);
            }

            return _running.WaitAsync(cancellationToken);
        }
    }

    private async Task<string?> RunAsync()
    {
        using var limit = new CancellationTokenSource(_longest);
        try
        {
            for (var attempt = 1; ; attempt++)
            {
                var refusal = await TryAsync(limit.Token).ConfigureAwait(false) switch
                {
                    Answer.Committed => null,
                    Answer.Seen => "a query sees what another transaction has not committed yet, so events would be sent for changes that are never made",
                    Answer.Shared => "every one of them has the same connection, so the outbox would send an event before the transaction that saves it is committed. Give the context a connection string instead of a connection; for SQLite in a test, one of a file",
                    Answer.Waited when attempt < Attempts => "",
                    Answer.Waited => "a query waits for every transaction that wrote to what it reads, so the outbox and the application would stop each other. On SQL Server turn on read committed snapshot isolation, once, with ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON, which waits until nothing else is connected to the database; WITH ROLLBACK IMMEDIATE at its end disconnects the others instead",
                    var answer => throw new InvalidOperationException($"{answer}"),
                };
                if (refusal is "") continue;
                _isChecked = refusal is null;
                if (_isChecked && !TestedProviders.Contains(_provider)) logger.LogUntested(typeof(TContext), _provider);
                return refusal is null ? null : $"The outbox and the inbox can't use the database of {typeof(TContext)}: {refusal}.";
            }
        }
        // Nobody who waits for it cancelled anything. SqlClient has exceptions of its own for a query that is cancelled while it runs.
        catch (Exception e) when (limit.IsCancellationRequested)
        {
            throw new TimeoutException($"The database of {typeof(TContext)} did not answer in {_longest.TotalSeconds:0} seconds. Checking what the outbox and the inbox need of it takes two connections at the same time; {nameof(EventsDatabaseOptions)}.{nameof(EventsDatabaseOptions.CheckIsolation)} turns the check off.", e);
        }
    }

    private async Task<Answer> TryAsync(CancellationToken cancellationToken)
    {
        var (writing, reading) = (scopes.CreateAsyncScope(), scopes.CreateAsyncScope());
        await using var disposedWriting = writing.ConfigureAwait(false);
        await using var disposedReading = reading.ConfigureAwait(false);
        var (writer, reader) = (writing.ServiceProvider.GetRequiredService<TContext>(), reading.ServiceProvider.GetRequiredService<TContext>());
        if (ReferenceEquals(writer.Database.GetDbConnection(), reader.Database.GetDbConnection())) return Answer.Shared;

        _provider = writer.Database.ProviderName;
        // No sender reads it. Two instances that check at the same moment have different ones.
        var id = -Random.Shared.Next(2, int.MaxValue);
        var limit = reader.Database.GetCommandTimeout();
        return await reader.ReadCommittedAsync(
                                async (_, token) =>
                                {
                                    // Everything the read below needs is there then, and nothing is left for it but to find the row.
                                    await IsThereAsync(token).ConfigureAwait(false);
                                    writer.ChangeTracker.Clear();
                                    var transaction = await writer.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, token).ConfigureAwait(false);
                                    await using (transaction.ConfigureAwait(false))
                                    {
                                        writer.Add(new OutboxLease { Id = id, Holder = Guid.Empty, ExpiresAt = DateTime.UnixEpoch });
                                        await writer.SaveChangesAsync(token).ConfigureAwait(false);
                                        reader.Database.SetCommandTimeout(LongestRead);
                                        try
                                        {
                                            return await IsThereAsync(token).ConfigureAwait(false) ? Answer.Seen : Answer.Committed;
                                        }
                                        catch (Exception e) when (IsFailure(e) && !token.IsCancellationRequested) { }
                                        finally
                                        {
                                            reader.Database.SetCommandTimeout(limit);
                                        }
                                    }

                                    // Unless this fails as well, and says what is wrong, it was the transaction the query waited for.
                                    await IsThereAsync(token).ConfigureAwait(false);
                                    return Answer.Waited;
                                },
                                cancellationToken
                            )
                           .ConfigureAwait(false);

        Task<bool> IsThereAsync(CancellationToken token) => reader.Set<OutboxLease>().IgnoreQueryFilters().AnyAsync(lease => lease.Id == id, token);

        // A strategy that retries wraps what it gave up on.
        static bool IsFailure(Exception? exception)
        {
            for (; exception is { }; exception = exception.InnerException)
            {
                if (exception is DbException or TimeoutException) return true;
            }

            return false;
        }
    }

    private enum Answer
    {
        /// <summary>A query reads what is committed, at once.</summary>
        Committed,
        Seen,
        Waited,

        /// <summary>Two contexts have one connection, and so one transaction.</summary>
        Shared,
    }
}

/// <summary>
///     The providers LaunchPad's own tests run on. The list is for a warning only: what a database does is tried out, and nothing else may depend on
///     its name.
/// </summary>
internal static class TestedProviders
{
    public static bool Contains(string? provider) =>
        provider is "Npgsql.EntityFrameworkCore.PostgreSQL" or "Microsoft.EntityFrameworkCore.SqlServer" or "Microsoft.EntityFrameworkCore.Sqlite";
}

internal static partial class Log
{
    [LoggerMessage(
        LogLevel.Warning,
        "The outbox and the inbox of {DbContext} use {Provider}, which LaunchPad isn't tested on. Its database passed the check of what they need, but that can't tell what the database does when a statement fails, so try out what the application counts on"
    )]
    public static partial void LogUntested(this ILogger logger, Type dbContext, string? provider);
}

/// <summary>
///     The tables of the application's outboxes. Two contexts whose outbox is in the same tables would have one lease, so the events of one of them
///     were never sent.
/// </summary>
internal sealed class OutboxTables(IOptions<EventsDatabaseOptions> options)
{
    private readonly Dictionary<(string? Provider, string Server, string Database, string Table), Type> _tables = [];

    /// <summary>Checks that no other context has the tables of a context's outbox.</summary>
    /// <exception cref="InvalidOperationException">Another context has them.</exception>
    public void ThrowIfShared(DbContext context)
    {
        if (!options.Value.CheckTables) return;
        var connection = context.Database.GetDbConnection();
        foreach (var entity in (Type[])[typeof(OutboxLease), typeof(LaunchPad.Events.OutboxMessage)])
        {
            var table = context.Model.FindEntityType(entity)!.GetSchemaQualifiedTableName()!;
            var type = context.GetType();
            lock (_tables)
            {
                if (_tables.TryAdd((context.Database.ProviderName, connection.DataSource, connection.Database, table), type)) continue;
                var other = _tables[(context.Database.ProviderName, connection.DataSource, connection.Database, table)];
                if (other == type) continue;
                throw new InvalidOperationException(
                    $"The outboxes of {other} and {type} are both in the table {table} of one database, and only one of them would be sent. Give the outbox of one of them tables of its own in its OnModelCreating, with HasDefaultSchema, or with ToTable on OutboxMessage and OutboxLease. If their connections choose different schemas, set {nameof(EventsDatabaseOptions)}.{nameof(EventsDatabaseOptions.CheckTables)} to false."
                );
            }
        }
    }
}
