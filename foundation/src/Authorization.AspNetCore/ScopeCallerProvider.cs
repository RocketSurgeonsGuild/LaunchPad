using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Says who the caller of its service scope is in an ASP.NET Core application: whom the scope was given, or the user of the Blazor
///     session, the hub call, the GraphQL operation or the HTTP request whose scope it is. Any other scope has no caller.
/// </summary>
/// <remarks>
///     The <see cref="HttpContext" /> that happens to be around is trusted only in the scope of its own request. When Alice's click or request
///     makes Bob's page do something, Bob's page runs with Alice's <see cref="HttpContext" /> around it.
/// </remarks>
internal sealed class ScopeCallerProvider(IServiceProvider services, AccessGuard guard, IHttpContextAccessor accessor) : ICallerProvider, ITransportCaller, IDisposable
{
    private Func<CancellationToken, ValueTask<ClaimsPrincipal?>>? _transport;
    private volatile bool _disposed;

    /// <summary>
    ///     Says that the scope is the one of a Blazor session.
    /// </summary>
    public void IsSession() => Is(SessionUserAsync);

    /// <summary>
    ///     Says that the scope is the one of a call to a SignalR hub. Its user is asked for each time: a client can refresh its sign-in while the
    ///     connection, or a method that streams, goes on.
    /// </summary>
    public void IsHubCall(HubCallerContext connection) => Is(_ => new(connection.User));

    /// <inheritdoc />
    public void Is(Func<CancellationToken, ValueTask<ClaimsPrincipal?>> user) => Interlocked.CompareExchange(ref _transport, user, null);

    public async ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken)
    {
        if (_disposed) return null;
        var caller = guard.Given is { } given ? await given(cancellationToken).ConfigureAwait(false)
            : Volatile.Read(ref _transport) is { } transport ? await transport(cancellationToken).ConfigureAwait(false)
            : RequestUser();
        // The scope may have ended while somebody was asked.
        return _disposed ? null : caller;
    }

    public void Dispose() => _disposed = true;

    // The session's own provider, asked each time: it knows when the user signed out or lost a role, if the application registered one that looks.
    private async ValueTask<ClaimsPrincipal?> SessionUserAsync(CancellationToken cancellationToken) =>
        services.GetService<AuthenticationStateProvider>() is { } session
            ? ( await session.GetAuthenticationStateAsync().WaitAsync(cancellationToken).ConfigureAwait(false) ).User
            : null;

    private ClaimsPrincipal? RequestUser()
    {
        if (accessor.HttpContext is not { } http) return null;
        try
        {
            // What the two scopes hold is compared and not the providers: a container such as Autofac makes more than one for a scope.
            if (!ReferenceEquals(http.RequestServices?.GetService<ScopeCallerProvider>(), this)) return null;
            // What runs on a WebSocket can have signed the user in itself, so there an anonymous request doesn't say that nobody is.
            return http.WebSockets.IsWebSocketRequest && !CallerClaims.IsSignedIn(http.User) ? null : http.User;
        }
        catch (ObjectDisposedException)
        {
            // Somebody else's request, which has ended.
            return null;
        }
    }
}
