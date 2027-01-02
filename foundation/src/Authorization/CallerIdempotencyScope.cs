using System.Security.Claims;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     An idempotency key belongs to the caller the check used, and not to whoever is around, whose stored answers that caller could get.
/// </summary>
/// <remarks>
///     A user is <c>user:{issuer}:{id}:{client}</c>, and the authentication type where the ID has no issuer of its own, with one such part for
///     each authenticated identity, and a service identity <c>service:{name}</c>. Each value is escaped, so that none of them can pass for two.
/// </remarks>
internal sealed class CallerIdempotencyScope : IIdempotencyScope
{
    public IdempotencyCaller GetCaller()
    {
        var handedOn = HandedOnCaller.Current
         ?? throw new InvalidOperationException(
                "Nothing says whose idempotency key this is: LaunchPad's authorization check didn't run before the key was looked up, so the key could be another caller's."
            );
        return handedOn.Caller switch
        {
            null => handedOn.IsUnknown ? IdempotencyCaller.Unknown : IdempotencyCaller.Anonymous,
            ServicePrincipal service => IdempotencyCaller.Named($"service:{Uri.EscapeDataString(service.ServiceName)}"),
            var user => User(user),
        };
    }

    // All of them: a caller with a cookie and a token isn't the one with the same cookie and somebody else's token. So one without an ID isn't
    // left out either, as it may be what tells two callers apart.
    private static IdempotencyCaller User(ClaimsPrincipal caller)
    {
        string?[] identities = [.. CallerClaims.Authenticated(caller).Select(User)];
        return identities.Length == 0 ? IdempotencyCaller.Anonymous
            : Array.TrueForAll(identities, static identity => identity is { }) ? IdempotencyCaller.Named(string.Join(';', identities))
                                                                                 : IdempotencyCaller.Unknown;
    }

    private static string? User(ClaimsIdentity identity)
    {
        if (CallerClaims.First(identity, CallerClaims.UserIds) is not { } id) return null;
        var client = CallerClaims.First(identity, CallerClaims.ClientIds)?.Value ?? "";
        // A claim made without an issuer has the same one everywhere, so it is an ID only among those of the same scheme.
        var scheme = id.Issuer == ClaimsIdentity.DefaultIssuer ? $":{Uri.EscapeDataString(identity.AuthenticationType ?? "")}" : "";
        return $"user:{Uri.EscapeDataString(id.Issuer)}:{Uri.EscapeDataString(id.Value)}:{Uri.EscapeDataString(client)}{scheme}";
    }
}
