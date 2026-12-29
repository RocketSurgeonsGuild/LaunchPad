using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     What LaunchPad reads of a caller. Only identities that are authenticated count.
/// </summary>
internal static class CallerClaims
{
    // The last one is what ASP.NET Core's JWT handler makes of "scp".
    private static readonly string[] ScopeClaims = ["scope", "scp", "http://schemas.microsoft.com/identity/claims/scope"];

    // The user first, and else the client application, whose token has no user.
    private static readonly string[] IdClaims = [ClaimTypes.NameIdentifier, "sub", "client_id", "azp", "appid"];

    private const int MaxIdLength = 256;

    public static bool IsSignedIn(ClaimsPrincipal? caller) => caller is not null && Authenticated(caller).Any();

    public static HashSet<string> Scopes(ClaimsPrincipal caller, RoleScopes roles)
    {
        var scopes = new HashSet<string>(StringComparer.Ordinal);
        var any = false;
        foreach (var identity in caller.Identities)
        {
            foreach (var claim in ScopeClaims.SelectMany(identity.FindAll))
            {
                // An empty claim says that the caller has no scope, so its roles don't count. Neither do they beside a claim of an identity that
                // isn't authenticated: it gives no scope, and must not give more than it says.
                any = true;
                if (identity.IsAuthenticated) scopes.UnionWith(claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            }
        }

        if (any || roles.IsEmpty) return scopes;
        foreach (var role in Authenticated(caller).SelectMany(identity => identity.FindAll(identity.RoleClaimType))) scopes.UnionWith(roles.Of(role.Value));
        return scopes;
    }

    /// <summary>
    ///     The caller's ID for the log, on one line and not endless: some issuers let users choose it.
    /// </summary>
    public static string Id(ClaimsPrincipal? caller)
    {
        if (!IsSignedIn(caller)) return "nobody";
        var id = IdClaims.SelectMany(type => Authenticated(caller!).Select(identity => identity.FindFirst(type)?.Value)).FirstOrDefault(id => !string.IsNullOrEmpty(id));
        return id is null ? "a caller without an ID" : string.Concat(id.Take(MaxIdLength).Select(it => char.IsControl(it) || it is '\u2028' or '\u2029' ? '?' : it));
    }

    private static IEnumerable<ClaimsIdentity> Authenticated(ClaimsPrincipal caller) => caller.Identities.Where(identity => identity.IsAuthenticated);
}
