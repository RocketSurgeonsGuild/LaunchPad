using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The inbox in the table of a DbContext, as the one that cleans it sees it. <see cref="EventInbox{TContext,TRequest}" /> fills it.
/// </summary>
internal sealed class InboxStore<TContext>(IServiceScopeFactory scopes, SnapshotIsolation<TContext> isolation) : IInboxStore
    where TContext : DbContext
{
    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            Databases.ThrowIfUnknown(
                context,
                "inbox",
                "; set Inbox = false on the event hosts that receive events with it, whose handlers then have to be safe to run twice for one event"
            );
            InboxScope<TContext>.ThrowIfTransient(context, scope.ServiceProvider);
        }

        await isolation.VerifyAsync(cancellationToken).ConfigureAwait(false);
    }

    // By this instance's clock, as the rows are written by an instance's too, and as a parameter, which goes through the application's converter.
    public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
    {
        var before = DateTimeOffset.UtcNow - retention;
        return scopes.WithContextAsync<TContext, int>(
            async (context, token) =>
            {
                if (context.IsSqlServer())
                {
                    await isolation.EnsureAsync(context, token).ConfigureAwait(false);
                    return await context.InTransactionAsync((_, retryToken) => DeleteOneByOneAsync(context, before, count, retryToken), token).ConfigureAwait(false);
                }

                return await Old(context, before).OrderBy(message => message.HandledAt).Take(count).ExecuteDeleteAsync(token).ConfigureAwait(false);
            },
            cancellationToken
        );
    }

    // A delete that looks for its rows waits for those of every handler that is running, whose transactions have written theirs. Reading doesn't,
    // and neither does a delete by key.
    private static async Task<int> DeleteOneByOneAsync(TContext context, DateTimeOffset before, int count, CancellationToken cancellationToken)
    {
        // In one order, so that instances that clean at the same time wait for each other and not in a circle.
        var keys = await Old(context, before)
                        .OrderBy(message => message.HandledAt)
                        .ThenBy(message => message.Key)
                        .Take(count)
                        .Select(message => message.Key)
                        .ToListAsync(cancellationToken)
                        .ConfigureAwait(false);
        foreach (var key in keys) await Messages(context).Where(message => message.Key == key).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        return keys.Count;
    }

    private static IQueryable<InboxMessage> Old(TContext context, DateTimeOffset before) => Messages(context).Where(message => message.HandledAt < before);

    private static IQueryable<InboxMessage> Messages(TContext context) => context.Set<InboxMessage>().IgnoreQueryFilters();
}
