using System.Diagnostics;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The outbox as one sender sees it: its lease and its rows. Everything is a query of Entity Framework Core's own, the same on every
///     database, and every time that is compared or stored comes from the database's clock, as two instances' clocks can disagree.
/// </summary>
internal sealed class OutboxStore<TContext>(IServiceScopeFactory scopes, TimeSpan leaseDuration)
    where TContext : DbContext
{
    private readonly Guid _holder = Guid.NewGuid();

    // When the lease this sender last took ends, by this process' monotonic clock. It is counted from before the database was asked, so it is
    // never later than what the database has.
    private long _leaseStart;
    private bool _held;

    private TimeSpan Remaining => _held ? leaseDuration - Stopwatch.GetElapsedTime(_leaseStart) : TimeSpan.Zero;

    /// <summary>Makes sure this sender holds the lease for at least <paramref name="needed" />, or says that it doesn't.</summary>
    public async Task<bool> HoldAsync(TimeSpan needed, CancellationToken cancellationToken)
    {
        if (Remaining >= needed) return true;

        var start = Stopwatch.GetTimestamp();
        _held = await WithContextAsync(TakeLeaseAsync, cancellationToken).ConfigureAwait(false);
        _leaseStart = start;
        return Remaining >= needed;
    }

    /// <summary>
    ///     The same for a sender that has already read events. Once the lease has ended, another instance may have sent them, so they have to be
    ///     read again even if this one gets the lease back.
    /// </summary>
    public Task<bool> RenewAsync(TimeSpan needed, CancellationToken cancellationToken) => Remaining > TimeSpan.Zero ? HoldAsync(needed, cancellationToken) : Task.FromResult(false);

    /// <summary>Ends the lease, so another instance doesn't wait for it to run out.</summary>
    public async Task ReleaseAsync(CancellationToken cancellationToken)
    {
        if (!_held) return;
        _held = false;
        await WithContextAsync(
                (context, token) => context.Set<OutboxLease>()
                                           .IgnoreQueryFilters()
                                           .Where(lease => lease.Id == OutboxLease.OutboxId && lease.Holder == _holder)
                                           .ExecuteUpdateAsync(set => set.SetProperty(lease => lease.ExpiresAt, _ => DateTimeOffset.UtcNow), token),
                cancellationToken
            )
           .ConfigureAwait(false);
    }

    /// <summary>The first events to send, without those of the given hosts and names.</summary>
    public Task<List<OutboxMessage>> ReadAsync(int count, IEnumerable<(string EventHost, string EventName)> except, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => except.Aggregate(
                                           Messages(context).AsNoTracking().Where(message => message.RefusedAt == null),
                                           static (messages, route) => messages.Where(message => message.EventHost != route.EventHost || message.EventName != route.EventName)
                                       )
                                      .OrderBy(message => message.Sequence)
                                      .Take(count)
                                      .ToListAsync(token),
            cancellationToken
        );

    /// <summary>
    ///     Deletes sent events, one key at a time in one transaction: on SQL Server one delete of many keys waited for the rows of writers that
    ///     had not committed yet, for longer than the lease.
    /// </summary>
    public Task DeleteAsync(IReadOnlyCollection<long> sequences, CancellationToken cancellationToken) =>
        WithContextAsync(
            async (context, token) =>
            {
                // A context that retries on failure takes a transaction only as a whole that it can run again.
                await context.Database.CreateExecutionStrategy()
                             .ExecuteAsync(
                                  async retryToken =>
                                  {
                                      await using var transaction = await context.Database.BeginTransactionAsync(retryToken).ConfigureAwait(false);
                                      foreach (var sequence in sequences)
                                      {
                                          await Messages(context).Where(message => message.Sequence == sequence).ExecuteDeleteAsync(retryToken).ConfigureAwait(false);
                                      }

                                      await transaction.CommitAsync(retryToken).ConfigureAwait(false);
                                  },
                                  token
                              )
                             .ConfigureAwait(false);
                return sequences.Count;
            },
            cancellationToken
        );

    /// <summary>Sets an event aside that the broker refused.</summary>
    public Task RefuseAsync(long sequence, string reason, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => Messages(context)
                               .Where(message => message.Sequence == sequence)
                               .ExecuteUpdateAsync(
                                    set => set.SetProperty(message => message.RefusedAt, _ => DateTimeOffset.UtcNow).SetProperty(message => message.RefusedReason, reason),
                                    token
                                ),
            cancellationToken
        );

    private static IQueryable<OutboxMessage> Messages(TContext context) => context.Set<OutboxMessage>().IgnoreQueryFilters();

    private async Task<bool> TakeLeaseAsync(TContext context, CancellationToken cancellationToken)
    {
        if (await UpdateLeaseAsync(context, cancellationToken).ConfigureAwait(false)) return true;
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

        return await UpdateLeaseAsync(context, cancellationToken).ConfigureAwait(false);
    }

    // One statement, so of several instances that ask at once the database lets one have it. SQL Server drops the fraction of AddSeconds.
    private async Task<bool> UpdateLeaseAsync(TContext context, CancellationToken cancellationToken)
    {
        var milliseconds = leaseDuration.TotalMilliseconds;
        return await context.Set<OutboxLease>()
                            .IgnoreQueryFilters()
                            .Where(lease => lease.Id == OutboxLease.OutboxId && ( lease.Holder == _holder || lease.ExpiresAt < DateTimeOffset.UtcNow ))
                            .ExecuteUpdateAsync(
                                 set => set.SetProperty(lease => lease.Holder, _holder)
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
