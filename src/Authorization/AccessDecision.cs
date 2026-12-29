using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     What the check decided about one request.
/// </summary>
/// <param name="Answer">The answer.</param>
/// <param name="Caller">The caller, or null when nobody is signed in.</param>
internal readonly record struct AccessDecision(AccessAnswer Answer, ClaimsPrincipal? Caller);

/// <summary>
///     The answers. A decision nobody made is the first one.
/// </summary>
internal enum AccessAnswer
{
    Forbidden,
    NotSignedIn,
    Allowed,
}
