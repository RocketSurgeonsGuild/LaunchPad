using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Answers with the caller the service scope was given, a service identity for example, and with nobody in any other scope. It is there where
///     nothing else says who the caller is, so that a service that asks for the caller works in a worker too.
/// </summary>
internal sealed class GivenCallerProvider(AccessGuard guard) : ICallerProvider
{
    public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => guard.Given is { } given ? given(cancellationToken) : default;
}
