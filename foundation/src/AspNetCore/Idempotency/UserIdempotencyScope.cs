using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     The default <see cref="IIdempotencyScope" /> of an ASP.NET Core application: the user of the current request, by the issuer and the value of
///     the <see cref="ClaimTypes.NameIdentifier" /> claim or else the <c>sub</c> claim. A user who is signed in without one is
///     <see cref="IdempotencyCaller.Unknown" />, so a request with a key fails. A request nobody is signed in for has no caller, and its key belongs to the
///     operation alone. Code that runs outside an HTTP request, or on a connection (a WebSocket or a SignalR hub) whose request nobody signed in for, may have a user this scope
///     doesn't know, so there the caller is <see cref="IdempotencyCaller.Unknown" /> too.
/// </summary>
/// <remarks>Only identities that are authenticated count, and each of them needs an ID: one without may be what tells two users apart.</remarks>
/// <param name="accessor">The accessor of the current request.</param>
[PublicAPI]
public sealed class UserIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    /// <inheritdoc />
    public IdempotencyCaller GetCaller()
    {
        // Without a request nothing says who it is: there may be a user, as in a method of a SignalR hub, or none, as in a background service.
        if (accessor.HttpContext is not { } http) return IdempotencyCaller.Unknown;

        var caller = CallerOf(http.User);
        // What runs on a connection, a Blazor session for example, can have signed the user in itself.
        return caller == IdempotencyCaller.Anonymous && IsConnection(http) ? IdempotencyCaller.Unknown : caller;
    }

    /// <summary>
    ///     Names a user as this scope does, for a scope of the application's own that knows the user from somewhere else, such as the connection of a
    ///     SignalR hub.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>
    ///     The caller: <see cref="IdempotencyCaller.Unknown" /> where an authenticated identity has no ID, and
    ///     <see cref="IdempotencyCaller.Anonymous" /> where no identity is authenticated.
    /// </returns>
    public static IdempotencyCaller CallerOf(ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        ClaimsIdentity[] identities = [.. user.Identities.Where(static identity => identity.IsAuthenticated)];
        if (identities.Length == 0) return IdempotencyCaller.Anonymous;

        var ids = Array.ConvertAll(identities, Id);
        return Array.TrueForAll(ids, static id => id is not null) ? IdempotencyCaller.Named(string.Join(';', ids)) : IdempotencyCaller.Unknown;
    }

    private static bool IsConnection(HttpContext http) =>
        http.WebSockets.IsWebSocketRequest || http.GetEndpoint()?.Metadata.GetMetadata<HubMetadata>() is { };

    // Both parts are escaped, so that no issuer, ID or number of identities can pass for another.
    private static string? Id(ClaimsIdentity identity) =>
        identity.FindAll(ClaimTypes.NameIdentifier).Concat(identity.FindAll("sub")).FirstOrDefault(static claim => !string.IsNullOrWhiteSpace(claim.Value)) is { } id
            ? $"{Uri.EscapeDataString(id.Issuer)}:{Uri.EscapeDataString(id.Value)}{Scheme(identity, id)}"
            : null;

    // A claim made without an issuer has the same one everywhere, so it is an ID only among those of the same scheme.
    private static string Scheme(ClaimsIdentity identity, Claim id) =>
        id.Issuer == ClaimsIdentity.DefaultIssuer ? $":{Uri.EscapeDataString(identity.AuthenticationType ?? "")}" : "";
}
