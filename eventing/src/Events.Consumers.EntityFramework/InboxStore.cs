using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     The inbox in the table of a DbContext, as the one that cleans and counts it sees it. <see cref="EventInbox{TContext,TRequest}" /> fills it.
/// </summary>
internal sealed class InboxStore<TContext>(IServiceScopeFactory scopes, EventsDatabase<TContext> database, TimeProvider timeProvider) : IInboxStore
    where TContext : DbContext
{
    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            var context = scope.ServiceProvider.GetRequiredService<TContext>();
            ThrowIfNotRelational(context);
            InboxScope<TContext>.ThrowIfTransient(context, scope.ServiceProvider);
        }

        await database.VerifyAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Checks that the context can have an inbox at all.</summary>
    public static void ThrowIfNotRelational(TContext context) =>
        context.ThrowIfNotRelational(
            "inbox",
            "; set Inbox = false on the event hosts that receive events with it, whose handlers then have to be safe to run twice for one event"
        );

    // A delete that looks for its rows can wait for those of every handler that is running, whose transactions have written theirs. Reading doesn't,
    // and neither does a delete by key. By this instance's clock, as the rows are written by an instance's too.
    public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
    {
        var before = timeProvider.GetUtcNow().UtcDateTime - retention;
        return scopes.WithContextAsync<TContext, int>(
            async (context, token) =>
            {
                await database.EnsureAsync(token).ConfigureAwait(false);
                // In one order, so that of the instances that clean at the same time one is ahead of all the others.
                var keys = await context.ReadCommittedAsync(
                                             (_, retryToken) => Messages(context)
                                                               .Where(message => message.HandledAt < before)
                                                               .OrderBy(message => message.HandledAt)
                                                               .ThenBy(message => message.Key)
                                                               .Take(count)
                                                               .Select(message => message.Key)
                                                               .ToListAsync(retryToken),
                                             token
                                         )
                                        .ConfigureAwait(false);
                // Most of the time there is nothing to delete, and a transaction can keep others from writing.
                return keys.Count == 0
                    ? 0
                    : await context.InTransactionAsync(
                                         async (_, retryToken) =>
                                         {
                                             var deleted = 0;
                                             foreach (var key in keys)
                                             {
                                                 // Another instance has deleted it, after this one waited for its transaction. That one is ahead, and
                                                 // does the rest; going on would be to wait for it again and again.
                                                 if (await Messages(context).Where(message => message.Key == key).ExecuteDeleteAsync(retryToken).ConfigureAwait(false) == 0) break;
                                                 deleted++;
                                             }

                                             return deleted;
                                         },
                                         token
                                     )
                                    .ConfigureAwait(false);
            },
            cancellationToken
        );
    }

    public Task<InboxContents> MeasureAsync(int most, CancellationToken cancellationToken) =>
        scopes.WithContextAsync<TContext, InboxContents>(
            async (context, token) =>
            {
                await database.EnsureAsync(token).ConfigureAwait(false);
                return await context.ReadCommittedAsync(
                                         async (_, retryToken) =>
                                         {
                                             var messages = Messages(context).AsNoTracking().OrderBy(message => message.HandledAt);
                                             var oldest = await messages.Select(message => (DateTime?)message.HandledAt).FirstOrDefaultAsync(retryToken).ConfigureAwait(false);
                                             return new InboxContents(oldest is null ? 0 : await messages.Take(most).CountAsync(retryToken).ConfigureAwait(false), oldest);
                                         },
                                         token
                                     )
                                    .ConfigureAwait(false);
            },
            cancellationToken
        );

    private static IQueryable<InboxMessage> Messages(TContext context) => context.Set<InboxMessage>().IgnoreQueryFilters();
}
