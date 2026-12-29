using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     What the outbox and the inbox do outside of any request: they use a DbContext of their own, in a scope of its own.
/// </summary>
internal static class ContextScopes
{
    private const string PostgreSql = "Npgsql.EntityFrameworkCore.PostgreSQL";

    public static async Task<T> WithContextAsync<TContext, T>(this IServiceScopeFactory scopes, Func<TContext, CancellationToken, Task<T>> action, CancellationToken cancellationToken)
        where TContext : DbContext
    {
        var scope = scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            return await action(scope.ServiceProvider.GetRequiredService<TContext>(), cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Checks that a context uses PostgreSQL, the only database the outbox and the inbox were proved on.</summary>
    /// <param name="scopes">Makes the scope.</param>
    /// <param name="what">What needs it: the outbox or the inbox.</param>
    /// <param name="instead">What to do without it, as the end of the sentence.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static Task VerifyAsync<TContext>(this IServiceScopeFactory scopes, string what, string instead, CancellationToken cancellationToken)
        where TContext : DbContext =>
        scopes.WithContextAsync<TContext, bool>(
            (context, _) => context.Database.ProviderName is var provider and not PostgreSql
                ? throw new NotSupportedException($"The {what} of {typeof(TContext)} needs PostgreSQL ({PostgreSql}), but the context uses {provider}{instead}.")
                : Task.FromResult(true),
            cancellationToken
        );
}
