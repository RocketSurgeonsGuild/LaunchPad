using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Opens a service scope with the caller of another one.
/// </summary>
[PublicAPI]
public static class CallerServiceScopeExtensions
{
    /// <summary>
    ///     Opens a service scope whose requests are sent by the caller of another scope. A scope that is opened in any other way has no caller, so
    ///     each request sent in it that not everyone may send is refused.
    /// </summary>
    /// <remarks>
    ///     The caller is that of the other scope for as long as both last: once either is disposed there is none, so work that goes on after an
    ///     HTTP request was answered doesn't have the request's user.
    /// </remarks>
    /// <param name="scopes">What opens the scope.</param>
    /// <param name="services">The services of the scope whose caller it is, such as the <see cref="IServiceProvider" /> a handler injects.</param>
    /// <returns>The scope, which has to be disposed.</returns>
    /// <example>
    ///     <code>
    ///     await using var scope = scopes.CreateAsyncScopeWithCallerOf(services);
    ///     await scope.ServiceProvider.GetRequiredService&lt;ISender&gt;().Send(new SaveLaunch.Request(launch));
    ///     </code>
    /// </example>
    public static AsyncServiceScope CreateAsyncScopeWithCallerOf(this IServiceScopeFactory scopes, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(services);

        var other = services.GetRequiredService<AccessGuard>();
        var scope = scopes.CreateAsyncScope();
        try
        {
            return  scope.ServiceProvider.GetRequiredService<AccessGuard>().TryGive(other.CallerAsync) 
                ? scope
                : throw new InvalidOperationException("The new service scope has a caller already.");
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }
}
