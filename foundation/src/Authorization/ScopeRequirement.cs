using Microsoft.AspNetCore.Authorization;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     The requirement of <see cref="RequireScopeAttribute" /> and <see cref="RequireAnyScopeAttribute" />.
/// </summary>
internal sealed record ScopeRequirement(IReadOnlyList<string> Scopes, bool All) : IAuthorizationRequirement
{
    public override string ToString() => $"{( All ? "every scope" : "one scope" )} of {string.Join(' ', Scopes)}";
}
