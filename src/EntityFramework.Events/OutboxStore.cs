using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The outbox in the tables of a DbContext. Everything is a query of Entity Framework Core's own, the same on every database, and every time
///     that is compared or stored comes from the database's clock.
/// </summary>
internal sealed class OutboxStore<TContext>(IServiceScopeFactory scopes) : IOutboxStore
    where TContext : DbContext
{
    private const string PostgreSql = "Npgsql.EntityFrameworkCore.PostgreSQL";

    // A sender on another database could read what isn't committed, or stop the application's writers.
    public Task VerifyAsync(CancellationToken cancellationToken) =>
        WithContextAsync(
            static (context, _) => context.Database.ProviderName is var provider and not PostgreSql
                ? throw new NotSupportedException($"The outbox of {typeof(TContext)} needs PostgreSQL ({PostgreSql}), but the context uses {provider}.")
                : Task.FromResult(true),
            cancellationToken
        );

    public Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken) =>
        WithContextAsync((context, token) => TakeLeaseAsync(context, holder, duration, token), cancellationToken);

    public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => context.Set<OutboxLease>()
                                       .IgnoreQueryFilters()
                                       .Where(lease => lease.Id == OutboxLease.OutboxId && lease.Holder == holder)
                                       .ExecuteUpdateAsync(set => set.SetProperty(lease => lease.ExpiresAt, _ => DateTimeOffset.UtcNow), token),
            cancellationToken
        );

    public Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken) =>
        WithContextAsync<IReadOnlyList<OutboxMessage>>(
            async (context, token) => await except.Aggregate(
                                           Messages(context).AsNoTracking().Where(message => message.RefusedAt == null),
                                           static (messages, route) => messages.Where(message => message.EventHost != route.EventHost || message.EventName != route.EventName)
                                       )
                                      .OrderBy(message => message.Sequence)
                                      .Take(count)
                                      .ToListAsync(token)
                                      .ConfigureAwait(false),
            cancellationToken
        );

    // One key at a time in one transaction: on SQL Server one delete of many keys waited for the rows of writers that had not committed yet, for
    // longer than the lease.
    public Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken) =>
        WithContextAsync(
            async (context, token) =>
            {
                // A context that retries on failure takes a transaction only as a whole that it can run again.
                await context.Database.CreateExecutionStrategy()
                             .ExecuteAsync(
                                  async retryToken =>
                                  {
                                      await using var transaction = await context.Database.BeginTransactionAsync(retryToken).ConfigureAwait(false);
                                      foreach (var sequence in messages.Select(message => message.Sequence))
                                      {
                                          await Messages(context).Where(message => message.Sequence == sequence).ExecuteDeleteAsync(retryToken).ConfigureAwait(false);
                                      }

                                      await transaction.CommitAsync(retryToken).ConfigureAwait(false);
                                  },
                                  token
                              )
                             .ConfigureAwait(false);
                return messages.Count;
            },
            cancellationToken
        );

    public Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => Messages(context)
                               .Where(row => row.Sequence == message.Sequence)
                               .ExecuteUpdateAsync(
                                    set => set.SetProperty(row => row.RefusedAt, _ => DateTimeOffset.UtcNow).SetProperty(row => row.RefusedReason, reason),
                                    token
                                ),
            cancellationToken
        );

    private static IQueryable<OutboxMessage> Messages(TContext context) => context.Set<OutboxMessage>().IgnoreQueryFilters();

    private static async Task<bool> TakeLeaseAsync(TContext context, Guid holder, TimeSpan duration, CancellationToken cancellationToken)
    {
        if (await UpdateLeaseAsync(context, holder, duration, cancellationToken).ConfigureAwait(false)) return true;
        var leases = context.Set<OutboxLease>().IgnoreQueryFilters().AsNoTracking().Where(lease => lease.Id == OutboxLease.OutboxId);
        if (await leases.AnyAsync(cancellationToken).ConfigureAwait(false)) return false;

        try
        {
            context.Add(new OutboxLease { Id = OutboxLease.OutboxId, Holder = Guid.Empty, ExpiresAt = DateTimeOffset.UnixEpoch });
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Another instance inserted it at the same moment; anything else is this sender's to report.
            if (!await leases.AnyAsync(cancellationToken).ConfigureAwait(false)) throw;
        }

        return await UpdateLeaseAsync(context, holder, duration, cancellationToken).ConfigureAwait(false);
    }

    // One statement, so of several instances that ask at once the database lets one have it. SQL Server drops the fraction of AddSeconds.
    private static async Task<bool> UpdateLeaseAsync(TContext context, Guid holder, TimeSpan duration, CancellationToken cancellationToken)
    {
        var milliseconds = duration.TotalMilliseconds;
        return await context.Set<OutboxLease>()
                            .IgnoreQueryFilters()
                            .Where(lease => lease.Id == OutboxLease.OutboxId && ( lease.Holder == holder || lease.ExpiresAt < DateTimeOffset.UtcNow ))
                            .ExecuteUpdateAsync(
                                 set => set.SetProperty(lease => lease.Holder, holder)
                                           .SetProperty(lease => lease.ExpiresAt, _ => DateTimeOffset.UtcNow.AddMilliseconds(milliseconds)),
                                 cancellationToken
                             )
                            .ConfigureAwait(false)
            == 1;
    }

    private async Task<T> WithContextAsync<T>(Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            return await action(scope.ServiceProvider.GetRequiredService<TContext>(), cancellationToken).ConfigureAwait(false);
        }
    }
}
