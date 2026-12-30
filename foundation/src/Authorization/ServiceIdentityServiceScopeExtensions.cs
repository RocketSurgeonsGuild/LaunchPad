using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Opens a service scope for work that has no user, and says who does it.
/// </summary>
/// <remarks>
///     The identity belongs to the new scope and ends with it. A scope that exists can't be given one, and a scope that is opened within this one has
///     no caller.
/// </remarks>
[PublicAPI]
public static class ServiceIdentityServiceScopeExtensions
{
    /// <summary>
    ///     Opens a service scope whose requests are sent by a service.
    /// </summary>
    /// <param name="scopes">What opens the scope.</param>
    /// <param name="identity">Who the service is, and what it may do.</param>
    /// <returns>The scope, which has to be disposed.</returns>
    public static AsyncServiceScope CreateAsyncScope(this IServiceScopeFactory scopes, ServiceIdentity identity) => new(scopes.CreateScope(identity));

    /// <summary>
    ///     Opens a service scope whose requests are sent by a service.
    /// </summary>
    /// <param name="scopes">What opens the scope.</param>
    /// <param name="identity">Who the service is, and what it may do.</param>
    /// <returns>The scope, which has to be disposed.</returns>
    public static IServiceScope CreateScope(this IServiceScopeFactory scopes, ServiceIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(identity);

        // Made anew each time it is asked for, so that nothing a handler adds to it stays.
        return CallerServiceScopeExtensions.Open(scopes, _ => new(new ServicePrincipal(identity)));
    }
}
