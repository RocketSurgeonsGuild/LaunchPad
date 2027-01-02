using System.Net.Http.Headers;
using System.Security.Claims;

using Microsoft.AspNetCore.Components.Authorization;

namespace Showcase.Dashboard.Identity;

/// <summary>
///     The access token of whoever the dashboard is working for right now: the user of the Blazor session at work, or of the HTTP request.
///     Every call to a service carries it, so each service decides for itself what that user may do.
/// </summary>
internal sealed class UserTokens(SessionTokens sessions, CircuitServicesAccessor circuit, IHttpContextAccessor http)
{
    /// <summary>The claim of the cookie that names the session its tokens are kept under.</summary>
    public const string SessionClaim = "showcase:session";

    /// <summary>The token of the user at work, or an empty one for nobody, whom the services refuse.</summary>
    public async ValueTask<string> GetAsync(CancellationToken cancellationToken)
    {
        if (circuit.Services is { } services)
        {
            var state = await services.GetRequiredService<AuthenticationStateProvider>().GetAuthenticationStateAsync();
            return await GetAsync(state.User, cancellationToken);
        }

        return http.HttpContext is { } context ? await GetAsync(context.User, cancellationToken) : "";
    }

    /// <summary>The token of <paramref name="user" />, or an empty one.</summary>
    public async ValueTask<string> GetAsync(ClaimsPrincipal user, CancellationToken cancellationToken) =>
        user.FindFirstValue(SessionClaim) is { Length: > 0 } sessionId ? await sessions.GetAccessTokenAsync(sessionId, cancellationToken) ?? "" : "";
}

/// <summary>Sends the user's token with each call of the gRPC and GraphQL clients. (The launch site's client has an option for it.)</summary>
internal sealed class UserTokenHandler(UserTokens tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (await tokens.GetAsync(cancellationToken) is { Length: > 0 } token) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
