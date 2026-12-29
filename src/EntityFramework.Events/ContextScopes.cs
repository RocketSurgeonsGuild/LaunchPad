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
    private const string ReadCommitted = "SET TRANSACTION ISOLATION LEVEL READ COMMITTED";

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
                        var transaction = await context.Database.BeginTransactionAsync(context.Isolation(), token).ConfigureAwait(false);
                        await using (transaction.ConfigureAwait(false))
                        {
                            var result = await action(context, token).ConfigureAwait(false);
                            await transaction.CommitAsync(token).ConfigureAwait(false);
                            return result;
                        }
                    },
                    cancellationToken
                );

    /// <summary>
    ///     Runs queries that don't need a transaction, at the isolation the outbox and the inbox count on. A connection to SQL Server that comes
    ///     from the pool still has the level of the last transaction on it, so after a serializable one of the application a query without a
    ///     transaction would wait for every writer. PostgreSQL leaves nothing behind.
    /// </summary>
    public static Task<T> ReadCommittedAsync<TContext, T>(this TContext context, Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
        where TContext : DbContext =>
        context.IsSqlServer()
            // As a whole, as a context that retries on failure does it on another connection.
            ? context.Database.CreateExecutionStrategy()
                     .ExecuteAsync(
                          async token =>
                          {
                              await context.Database.OpenConnectionAsync(token).ConfigureAwait(false);
                              try
                              {
                                  await context.Database.ExecuteSqlRawAsync(ReadCommitted, token).ConfigureAwait(false);
                                  return await action(context, token).ConfigureAwait(false);
                              }
                              finally
                              {
                                  await context.Database.CloseConnectionAsync().ConfigureAwait(false);
                              }
                          },
                          cancellationToken
                      )
            : action(context, cancellationToken);

    /// <summary>
    ///     Keeps the level of a transaction that is about to begin from the queries that get its connection next, when what this returns is
    ///     disposed after the transaction is.
    /// </summary>
    public static async Task<IAsyncDisposable> KeepIsolationAsync(this DbContext context, IsolationLevel level, CancellationToken cancellationToken)
    {
        if (!context.IsSqlServer() || level == IsolationLevel.ReadCommitted) return new Isolated(null);
        // Or the connection is back in its pool when the transaction ends.
        await context.Database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return new Isolated(context);
    }

    /// <summary>The isolation of a transaction for which nobody asked for another, which SQL Server has to be told.</summary>
    public static IsolationLevel Isolation(this DbContext context) => context.IsSqlServer() ? IsolationLevel.ReadCommitted : IsolationLevel.Unspecified;

    private sealed class Isolated(DbContext? context) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            if (context is null) return;
            try
            {
                await context.Database.ExecuteSqlRawAsync(ReadCommitted, CancellationToken.None).ConfigureAwait(false);
            }
            // The connection was lost, and its level with it. What the transaction ended with is what counts.
            catch (Exception e) when (e is DbException or InvalidOperationException) { }
            finally
            {
                await context.Database.CloseConnectionAsync().ConfigureAwait(false);
            }
        }
    }
}
