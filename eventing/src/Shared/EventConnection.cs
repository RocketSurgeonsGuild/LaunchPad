using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Producers;

/// <summary>What the transports have in common when a client asks to connect to an event host.</summary>
internal static class EventConnection
{
    /// <summary>When the client's token or sign-in expires, or null when it has no expiry or the client isn't signed in.</summary>
    /// <remarks>
    ///     A middleware that puts another user in the context, such as one that adds claims, makes ASP.NET Core forget how the client signed in, and
    ///     with it the expiry. Then authentication is asked again, and the answer put where SignalR looks for it too.
    /// </remarks>
    public static async ValueTask<DateTimeOffset?> ExpiresAtAsync(HttpContext context)
    {
        if (context.Features.Get<IAuthenticateResultFeature>() is not { } feature) return null;
        // The scheme authorization names when all it knows is the user.
        if (feature.AuthenticateResult is { } known && known.Ticket?.AuthenticationScheme != "context.User") return known.Properties?.ExpiresUtc;
        if (!context.User.Identities.Any(static identity => identity.IsAuthenticated)) return null;
        if (context.RequestServices.GetService<IAuthenticationSchemeProvider>() is not { } provider) return null;

        var schemes = await SchemesAsync(context).ConfigureAwait(false);
        if (schemes.Count == 0 && await provider.GetDefaultAuthenticateSchemeAsync().ConfigureAwait(false) is { } scheme) schemes = [scheme.Name];
        DateTimeOffset? expiresAt = null;
        foreach (var name in schemes)
        {
            // The earliest, as where ASP.NET Core puts the results of several schemes together.
            if (( await context.AuthenticateAsync(name).ConfigureAwait(false) ).Properties?.ExpiresUtc is { } expires && !( expires >= expiresAt )) expiresAt = expires;
        }

        if (expiresAt is { }) feature.AuthenticateResult = AuthenticateResult.Success(new(context.User, new() { ExpiresUtc = expiresAt }, schemes[0]));
        return expiresAt;
    }

    /// <summary>
    ///     Asks the client to sign in again, as ASP.NET Core's authorization does for this endpoint. Authentication can accept a token for some
    ///     minutes after it expired, for clocks that differ, and a connection that ends at once would only be opened again and again.
    /// </summary>
    public static async Task ChallengeAsync(HttpContext context)
    {
        var schemes = await SchemesAsync(context).ConfigureAwait(false);
        if (schemes.Count == 0) await context.ChallengeAsync().ConfigureAwait(false);
        foreach (var scheme in schemes) await context.ChallengeAsync(scheme).ConfigureAwait(false);
    }

    // Those the endpoint's authorization names, or none where it leaves it to the application's default.
    private static async Task<IReadOnlyList<string>> SchemesAsync(HttpContext context)
    {
        var policy = context.GetEndpoint()?.Metadata is { } metadata
            ? await AuthorizationPolicy.CombineAsync(
                                            context.RequestServices.GetRequiredService<IAuthorizationPolicyProvider>(),
                                            metadata.GetOrderedMetadata<IAuthorizeData>(),
                                            metadata.GetOrderedMetadata<AuthorizationPolicy>()
                                        )
                                       .ConfigureAwait(false)
            : null;
        return policy?.AuthenticationSchemes ?? [];
    }

    /// <summary>Answers a client that is over a limit, before anything of the stream is sent.</summary>
    public static Task RefuseAsync(HttpContext context, ConnectionRefusal refusal) =>
        ( refusal == ConnectionRefusal.User
            ? TypedResults.Problem("This user has as many event connections as one user can have. Close one of them first.", statusCode: StatusCodes.Status429TooManyRequests)
            : TypedResults.Problem("This server has as many event connections as it can have. Try again later.", statusCode: StatusCodes.Status503ServiceUnavailable) )
       .ExecuteAsync(context);
}
