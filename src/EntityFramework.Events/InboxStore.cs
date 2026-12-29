using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     The inbox in the table of a DbContext, as the one that cleans it sees it. <see cref="EventInbox{TContext,TRequest}" /> fills it.
/// </summary>
internal sealed class InboxStore<TContext>(IServiceScopeFactory scopes) : IInboxStore
    where TContext : DbContext
{
    public async Task VerifyAsync(CancellationToken cancellationToken)
    {
        await scopes.VerifyAsync<TContext>("inbox", "; set Inbox = false on the event hosts that receive events with it, whose handlers then have to be safe to run twice for one event", cancellationToken).ConfigureAwait(false);

        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false)) InboxScope<TContext>.ThrowIfTransient(scope.ServiceProvider.GetRequiredService<TContext>(), scope.ServiceProvider);
    }

    // By this instance's clock, as the rows are written by an instance's too, and as a parameter, which goes through the application's converter.
    public Task<int> DeleteAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
    {
        var before = DateTimeOffset.UtcNow - retention;
        return scopes.WithContextAsync<TContext, int>(
            (context, token) => context.Set<InboxMessage>()
                                       .IgnoreQueryFilters()
                                       .Where(message => message.HandledAt < before)
                                       .OrderBy(message => message.HandledAt)
                                       .Take(count)
                                       .ExecuteDeleteAsync(token),
            cancellationToken
        );
    }
}
