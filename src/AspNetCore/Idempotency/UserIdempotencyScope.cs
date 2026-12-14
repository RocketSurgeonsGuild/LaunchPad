using System.Security.Claims;

using Microsoft.AspNetCore.Http;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.AspNetCore;

/// <summary>
///     The default <see cref="IIdempotencyScope" /> of an ASP.NET Core application: the ID of the authenticated user of the current request, its
///     <see cref="ClaimTypes.NameIdentifier" /> claim or else its <c>sub</c> claim. An anonymous request, or one with no such claim, has no
///     scope, and its key belongs to the operation alone.
/// </summary>
/// <param name="accessor">The accessor of the current request.</param>
[PublicAPI]
public sealed class UserIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    /// <inheritdoc />
    public string? GetScope() =>
        accessor.HttpContext?.User is { Identity.IsAuthenticated: true, } user
            ? user.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? user.FindFirst("sub")?.Value
            : null;
}
