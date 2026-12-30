using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     The outbox in the tables of a DbContext. Everything is a query of Entity Framework Core's own, the same on every database, and every time
///     that is compared or stored comes from the database's clock.
/// </summary>
internal sealed class OutboxStore<TContext>(IServiceScopeFactory scopes, EventsDatabase<TContext> database, OutboxTables tables) : IOutboxStore
    where TContext : DbContext
{
    // The database's clock is rounded, to a 300th of a second on SQL Server and to a whole one elsewhere, and the holder counts its lease from
    // before it asked.
    private static readonly TimeSpan _rounding = TimeSpan.FromSeconds(1);

    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            context.ThrowIfNotRelational("outbox", "");
            tables.ThrowIfShared(context);
        }

        await database.VerifyAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken) =>
        WithContextAsync((context, token) => TakeLeaseAsync(context, holder, duration, token), cancellationToken);

    // Not now but a second ago: the next sender can ask within the same step of the database's clock, and a lease that ends now has not ended before now.
    public Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => context.Set<OutboxLease>()
                                       .IgnoreQueryFilters()
                                       .Where(lease => lease.Id == OutboxLease.OutboxId && lease.Holder == holder)
                                       .ExecuteUpdateAsync(set => set.SetProperty(lease => lease.ExpiresAt, _ => DateTime.UtcNow.AddSeconds(-1)), token),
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
    // longer than the lease. Its number doesn't tell a row for good: a server that takes over from one that failed can lack the last rows, and give
    // their numbers to events that were not sent yet.
    public Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken) =>
        scopes.WithContextAsync<TContext, int>(
            (context, token) => context.InTransactionAsync(
                async (_, retryToken) =>
                {
                    foreach (var (sequence, eventId) in messages.Select(message => (message.Sequence, message.EventId)))
                    {
                        await Messages(context).Where(message => message.Sequence == sequence && message.EventId == eventId).ExecuteDeleteAsync(retryToken).ConfigureAwait(false);
                    }

                    return messages.Count;
                },
                token
            ),
            cancellationToken
        );

    public Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) =>
            {
                // It is the broker's text. If it can't be written the event is tried again and again, and no other is sent. PostgreSQL has no text
                // with a NUL in it.
                var text = context.Model.FindEntityType(typeof(OutboxMessage))!.FindProperty(nameof(OutboxMessage.RefusedReason))!.Fit(reason.Replace('\0', '\uFFFD'));
                return Messages(context)
                      .Where(row => row.Sequence == message.Sequence && row.EventId == message.EventId)
                      .ExecuteUpdateAsync(
                           set => set.SetProperty(row => row.RefusedAt, _ => DateTime.UtcNow).SetProperty(row => row.RefusedReason, text),
                           token
                       );
            },
            cancellationToken
        );

    private static IQueryable<OutboxMessage> Messages(TContext context) => context.Set<OutboxMessage>().IgnoreQueryFilters();

    private static async Task<bool> TakeLeaseAsync(TContext context, Guid holder, TimeSpan duration, CancellationToken cancellationToken)
    {
        // What a failed attempt of a context that retries left.
        context.ChangeTracker.Clear();
        if (await UpdateLeaseAsync(context, holder, duration, cancellationToken).ConfigureAwait(false)) return true;
        var leases = context.Set<OutboxLease>().IgnoreQueryFilters().AsNoTracking().Where(lease => lease.Id == OutboxLease.OutboxId);
        if (await leases.AnyAsync(cancellationToken).ConfigureAwait(false)) return false;

        try
        {
            context.Add(new OutboxLease { Id = OutboxLease.OutboxId, Holder = Guid.Empty, ExpiresAt = DateTime.UnixEpoch });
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
        var milliseconds = ( duration + _rounding ).TotalMilliseconds;
        var updated = await context.Set<OutboxLease>()
                            .IgnoreQueryFilters()
                            .Where(lease => lease.Id == OutboxLease.OutboxId && ( lease.Holder == holder || lease.ExpiresAt < DateTime.UtcNow ))
                            .ExecuteUpdateAsync(
                                 set => set.SetProperty(lease => lease.Holder, holder)
                                           .SetProperty(lease => lease.ExpiresAt, _ => DateTime.UtcNow.AddMilliseconds(milliseconds)),
                                 cancellationToken
                             )
                            .ConfigureAwait(false);
        // SQL Server counts the rows a trigger writes too, which runs even when nothing was updated.
        return updated != 0
            && await context.Set<OutboxLease>().IgnoreQueryFilters().AnyAsync(lease => lease.Id == OutboxLease.OutboxId && lease.Holder == holder, cancellationToken).ConfigureAwait(false);
    }

    private Task<T> WithContextAsync<T>(Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken) =>
        scopes.WithContextAsync<TContext, T>(
            async (context, token) =>
            {
                await database.EnsureAsync(token).ConfigureAwait(false);
                return await context.ReadCommittedAsync(action, token).ConfigureAwait(false);
            },
            cancellationToken
        );
}
