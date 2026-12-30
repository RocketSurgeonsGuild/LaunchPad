using System.Collections.Concurrent;
using System.Data;
using System.Data.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     What the outbox and the inbox do outside of any request: they use a DbContext of their own, in a scope of its own.
/// </summary>
internal static class ContextScopes
{
    // The providers whose transactions are stricter than they were asked for, by the names they give themselves: SQLite's take its one write lock.
    private static readonly ConcurrentDictionary<string, bool> _stricter = [];

    /// <summary>Uses a DbContext of its own, in a scope of its own.</summary>
    /// <exception cref="OperationCanceledException">It was cancelled, whatever the database's client calls that.</exception>
    public static async Task<T> WithContextAsync<TContext, T>(this IServiceScopeFactory scopes, Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
        where TContext : DbContext
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            try
            {
                return await action(scope.ServiceProvider.GetRequiredService<TContext>(), cancellationToken).ConfigureAwait(false);
            }
            // SqlClient says of a query that was cancelled while it ran that it failed, with one of several exceptions, and an application that
            // stops would report an error.
            catch (Exception e) when (e is not OperationCanceledException && cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(e.Message, e, cancellationToken);
            }
        }
    }

    /// <summary>Checks that a context has a database with tables and transactions.</summary>
    /// <param name="context">The context.</param>
    /// <param name="what">What needs it: the outbox or the inbox.</param>
    /// <param name="instead">What to do without it, as the end of the sentence.</param>
    public static void ThrowIfNotRelational(this DbContext context, string what, string instead)
    {
        if (context.Database.IsRelational()) return;
        throw new NotSupportedException($"The {what} of {context.GetType()} needs a relational database, but the context uses {context.Database.ProviderName}{instead}.");
    }

    /// <summary>Cuts a text that is only there to be read to the length the application's model gives its column.</summary>
    public static string Fit(this IReadOnlyProperty property, string text)
    {
        if (property.GetMaxLength() is not { } length || text.Length <= length) return text;
        // Half of a pair is no text.
        return text[..( length > 0 && char.IsHighSurrogate(text[length - 1]) ? length - 1 : length )];
    }

    /// <summary>Runs queries in one transaction, all of them again when a context that retries on failure does.</summary>
    public static Task<T> InTransactionAsync<TContext, T>(this TContext context, Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
        where TContext : DbContext =>
        // Such a context takes a transaction only as a whole that it can run again.
        context.Database.CreateExecutionStrategy()
               .ExecuteAsync(
                    async token =>
                    {
                        var transaction = await context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token).ConfigureAwait(false);
                        await using (transaction.ConfigureAwait(false))
                        {
                            var result = await action(context, token).ConfigureAwait(false);
                            // Not cancelled when the application stops: nobody would know whether it is committed, and Entity Framework Core reports
                            // an error of its own for it.
                            await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
                            return result;
                        }
                    },
                    cancellationToken
                );

    /// <summary>
    ///     Runs queries that don't need a transaction, at the isolation the outbox and the inbox count on. A connection that comes from a pool can
    ///     still have the level of the last transaction on it, as SQL Server's do, so after a serializable one of the application a query without
    ///     a transaction would wait for every writer.
    /// </summary>
    public static Task<T> ReadCommittedAsync<TContext, T>(this TContext context, Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
        where TContext : DbContext =>
        // As a whole, as a context that retries on failure does it on another connection.
        context.Database.CreateExecutionStrategy()
               .ExecuteAsync(
                    async token =>
                    {
                        await context.Database.OpenConnectionAsync(token).ConfigureAwait(false);
                        try
                        {
                            await context.ResetIsolationAsync(token).ConfigureAwait(false);
                            return await action(context, token).ConfigureAwait(false);
                        }
                        finally
                        {
                            await context.Database.CloseConnectionAsync().ConfigureAwait(false);
                        }
                    },
                    cancellationToken
                );

    /// <summary>
    ///     Gives the open connection of a context the isolation of a transaction that reads what is committed, which it keeps when that is over.
    /// </summary>
    public static async Task ResetIsolationAsync(this DbContext context, CancellationToken cancellationToken)
    {
        // It would wait for whoever writes, and has nothing to reset: every transaction there is the same.
        if (context.BeginsStricter()) return;
        var transaction = await context.Database.GetDbConnection().BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            context.Began(transaction);
            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Whether a transaction of the context's database that is to read what is committed is a stricter one.</summary>
    public static bool BeginsStricter(this DbContext context) => _stricter.ContainsKey(context.Database.ProviderName!);

    /// <summary>Remembers what the database made of a transaction that was to read what is committed.</summary>
    public static void Began(this DbContext context, DbTransaction transaction)
    {
        if (transaction.IsolationLevel == IsolationLevel.Serializable) _stricter.TryAdd(context.Database.ProviderName!, true);
    }
}
