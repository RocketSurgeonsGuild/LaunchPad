using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>The databases the outbox and the inbox were proved on, by the names of their providers, none of which this package references.</summary>
internal static class Databases
{
    private const string PostgreSql = "Npgsql.EntityFrameworkCore.PostgreSQL";
    private const string SqlServer = "Microsoft.EntityFrameworkCore.SqlServer";

    public static bool IsSqlServer(this DbContext context) => context.Database.ProviderName == SqlServer;

    /// <summary>Checks that a context uses one of them.</summary>
    /// <param name="context">The context.</param>
    /// <param name="what">What needs it: the outbox or the inbox.</param>
    /// <param name="instead">What to do without it, as the end of the sentence.</param>
    public static void ThrowIfUnknown(DbContext context, string what, string instead)
    {
        if (context.Database.ProviderName is PostgreSql or SqlServer) return;
        throw new NotSupportedException(
            $"The {what} of {context.GetType()} needs PostgreSQL ({PostgreSql}) or SQL Server ({SqlServer}), but the context uses {context.Database.ProviderName}{instead}."
        );
    }
}

/// <summary>
///     Checks that the SQL Server database of a context has read committed snapshot isolation. Without it a query waits for every transaction that
///     wrote to what it reads: the sender for the application's, and those for the sender.
/// </summary>
/// <remarks>
///     It is checked when the application starts, which doesn't fail because the database can't be reached. Then it is checked again before the
///     outbox or the inbox is used.
/// </remarks>
internal sealed class SnapshotIsolation<TContext>(IServiceScopeFactory scopes)
    where TContext : DbContext
{
    // A client that retries on failure would have the application wait for minutes.
    private static readonly TimeSpan _longestStart = TimeSpan.FromSeconds(10);

    private volatile bool _isOn;
    private volatile bool _isUnreachable;

    /// <summary>Checks it when the application starts, if the database can be reached.</summary>
    /// <exception cref="InvalidOperationException">It is off.</exception>
    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        // The outbox and the inbox of a context both ask, and one of them has waited long enough.
        if (_isOn || _isUnreachable) return;

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_longestStart);
        bool isOff;
        try
        {
            isOff = await scopes.WithContextAsync<TContext, bool>(IsOffAsync, limit.Token).ConfigureAwait(false);
        }
        // Whatever the client says of a database that isn't there yet.
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            _isUnreachable = true;
            return;
        }

        ThrowIf(isOff);
    }

    /// <summary>Checks it if that is still to be done.</summary>
    /// <exception cref="InvalidOperationException">It is off.</exception>
    public async Task EnsureAsync(TContext context, CancellationToken cancellationToken)
    {
        if (!_isOn) ThrowIf(await IsOffAsync(context, cancellationToken).ConfigureAwait(false));
    }

    // By name: in Azure SQL Database the ID that DB_ID() answers can be another one than the view's. Every account sees the row of the database it is
    // connected to, whatever else it may not see.
    private static async Task<bool> IsOffAsync(TContext context, CancellationToken cancellationToken) =>
        context.IsSqlServer()
     && await context.ReadCommittedAsync(
                          (_, token) => context.Database
                                               .SqlQueryRaw<bool>("SELECT is_read_committed_snapshot_on AS [Value] FROM sys.databases WHERE name = DB_NAME()")
                                               .AnyAsync(isOn => !isOn, token),
                          cancellationToken
                      )
                     .ConfigureAwait(false);

    private void ThrowIf(bool isOff)
    {
        if (isOff)
        {
            throw new InvalidOperationException(
                $"The outbox and the inbox of {typeof(TContext)} need read committed snapshot isolation, which is off in its SQL Server database: their queries and the application's transactions would wait for each other. Turn it on once with ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON, which waits until nothing else is connected to the database; WITH ROLLBACK IMMEDIATE at its end disconnects the others instead."
            );
        }

        _isOn = true;
    }
}
