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

    // As many as the inbox deletes in one transaction, for the same reasons.
    private const int BatchSize = 100;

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

    // DateTime.UtcNow is the database's clock in a query, here and below. DateTimeOffset.UtcNow would be too, but not on SQLite.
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

    public Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken) =>
        WithContextAsync(
            (context, token) => Row(context, message.Sequence, message.EventId)
               .ExecuteUpdateAsync(
                    set =>
                    {
                        set.SetProperty(row => row.Attempts, row => row.Attempts + 1);
                        if (isReported) set.SetProperty(row => row.ReportedAt, _ => DateTime.UtcNow);
                    },
                    token
                ),
            cancellationToken
        );

    public Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken) =>
        WithContextAsync<IReadOnlyList<OutboxMessage>>(
            async (context, token) => await Behind(Messages(context).AsNoTracking().Where(message => message.RefusedAt != null), after)
                                           .OrderBy(message => message.RefusedAt)
                                           .ThenBy(message => message.Sequence)
                                           .Take(count)
                                           .ToListAsync(token)
                                           .ConfigureAwait(false),
            cancellationToken
        );

    public async Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken)
    {
        // Up to the last one there is now, so that one that is refused again meanwhile, which is behind all others then, isn't sent a second time.
        var before = await WithContextAsync((context, token) => Messages(context).MaxAsync(message => message.RefusedAt, token), cancellationToken).ConfigureAwait(false);
        return before is null
            ? 0
            : await ChangeRefusedAsync(
                  messages => messages.Where(message => ( eventId == null || message.EventId == eventId ) && message.RefusedAt <= before),
                  static (row, token) => row.ExecuteUpdateAsync(
                      set => set.SetProperty(message => message.RefusedAt, _ => null)
                                .SetProperty(message => message.RefusedReason, _ => null)
                                .SetProperty(message => message.ReportedAt, _ => null)
                                .SetProperty(message => message.Attempts, 0),
                      token
                  ),
                  int.MaxValue,
                  cancellationToken
              )
             .ConfigureAwait(false);
    }

    public Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
    {
        // Seconds, as SQL Server's milliseconds end after 24 days.
        var seconds = -Math.Ceiling(retention.TotalSeconds);
        return ChangeRefusedAsync(
            messages => messages.Where(message => message.RefusedAt < DateTime.UtcNow.AddSeconds(seconds)),
            static (row, token) => row.ExecuteDeleteAsync(token),
            count,
            cancellationToken
        );
    }

    // The index on RefusedAt and Sequence has all of it, so no more than the counted rows is read, and of the first event its row.
    public Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken) =>
        WithContextAsync(
            async (context, token) =>
            {
                var waiting = Messages(context).AsNoTracking().Where(message => message.RefusedAt == null);
                var oldest = await waiting.OrderBy(message => message.Sequence).Select(message => (DateTimeOffset?)message.Time).FirstOrDefaultAsync(token).ConfigureAwait(false);
                return new OutboxBacklog(
                    oldest is null ? 0 : await waiting.OrderBy(message => message.Sequence).Take(most).CountAsync(token).ConfigureAwait(false),
                    oldest,
                    await Messages(context).AsNoTracking().Where(message => message.RefusedAt != null).OrderBy(message => message.RefusedAt).Take(most).CountAsync(token).ConfigureAwait(false)
                );
            },
            cancellationToken
        );

    // By their keys, as DeleteAsync does it.
    private async Task<int> ChangeRefusedAsync(
        Func<IQueryable<OutboxMessage>, IQueryable<OutboxMessage>> which,
        Func<IQueryable<OutboxMessage>, CancellationToken, Task<int>> change,
        int count,
        CancellationToken cancellationToken
    )
    {
        var changed = 0;
        while (changed < count)
        {
            var size = Math.Min(BatchSize, count - changed);
            var keys = await WithContextAsync(
                                 (context, token) => which(Messages(context).Where(message => message.RefusedAt != null))
                                                    .OrderBy(message => message.RefusedAt)
                                                    .ThenBy(message => message.Sequence)
                                                    .Take(size)
                                                    .Select(message => new { message.Sequence, message.EventId })
                                                    .ToListAsync(token),
                                 cancellationToken
                             )
                            .ConfigureAwait(false);
            if (keys.Count == 0) break;
            var batch = await scopes.WithContextAsync<TContext, int>(
                                         (context, token) => context.InTransactionAsync(
                                             async (_, retryToken) =>
                                             {
                                                 var rows = 0;
                                                 foreach (var key in keys)
                                                 {
                                                     var row = which(Row(context, key.Sequence, key.EventId).Where(message => message.RefusedAt != null));
                                                     rows += await change(row, retryToken).ConfigureAwait(false) > 0 ? 1 : 0;
                                                 }

                                                 return rows;
                                             },
                                             token
                                         ),
                                         cancellationToken
                                     )
                                    .ConfigureAwait(false);
            changed += batch;
            // One that somebody else changed after it was read counts for them. It isn't read again, so this ends.
            if (keys.Count < size) break;
        }

        return changed;
    }

    // Where the last page ended. Both parts, as several can be refused in one step of the database's clock.
    private static IQueryable<OutboxMessage> Behind(IQueryable<OutboxMessage> messages, OutboxMessage? after) =>
        after is not { RefusedAt: { } refusedAt, Sequence: var sequence }
            ? messages
            : messages.Where(message => message.RefusedAt > refusedAt || ( message.RefusedAt == refusedAt && message.Sequence > sequence ));

    private static IQueryable<OutboxMessage> Row(TContext context, long sequence, string eventId) =>
        Messages(context).Where(message => message.Sequence == sequence && message.EventId == eventId);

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
