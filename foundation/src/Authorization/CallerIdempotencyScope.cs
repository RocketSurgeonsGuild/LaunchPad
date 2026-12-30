using System.Security.Claims;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     An idempotency key belongs to the caller the check used, and not to whoever is around, whose stored answers that caller could get.
/// </summary>
/// <remarks>
///     A user is <c>user:{issuer}:{id}:{client}</c>, with one such part for each authenticated identity, and a service identity
///     <c>service:{name}</c>. Each value is escaped, so that none of them can pass for two.
/// </remarks>
internal sealed class CallerIdempotencyScope : IIdempotencyScope
{
    public string? GetScope()
    {
        var handedOn = HandedOnCaller.Current
         ?? throw new InvalidOperationException(
                "Nothing says whose idempotency key this is: LaunchPad's authorization check didn't run before the key was looked up, so the key could be another caller's."
            );
        return handedOn.Caller switch
        {
            null => null,
            ServicePrincipal service => $"service:{Uri.EscapeDataString(service.ServiceName)}",
            var user => User(user),
        };
    }

    // All of them: a caller with a cookie and a token isn't the one with the same cookie and somebody else's token. So one without an ID isn't
    // left out either, as it may be what tells two callers apart.
    private static string User(ClaimsPrincipal caller) => string.Join(';', CallerClaims.Authenticated(caller).Select(User));

    private static string User(ClaimsIdentity identity)
    {
        var id = CallerClaims.First(identity, CallerClaims.UserIds)
         ?? throw new InvalidOperationException(
                $"The caller is signed in and has no ID, so an idempotency key can't be told from another caller's. Give each authenticated identity of the caller a \"{ClaimTypes.NameIdentifier}\" or \"sub\" claim, or register an {nameof(IIdempotencyScope)} that knows who it is."
            );
        var client = CallerClaims.First(identity, CallerClaims.ClientIds)?.Value ?? "";
        return $"user:{Uri.EscapeDataString(id.Issuer)}:{Uri.EscapeDataString(id.Value)}:{Uri.EscapeDataString(client)}";
    }
}
