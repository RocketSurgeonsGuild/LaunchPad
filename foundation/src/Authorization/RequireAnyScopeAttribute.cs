using Microsoft.AspNetCore.Authorization;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Only a caller with at least one of the scopes it names may send the request.
/// </summary>
/// <remarks>Scopes are read as for <see cref="RequireScopeAttribute" />.</remarks>
/// <remarks>
///     Requires one of these scopes.
/// </remarks>
/// <param name="scopes">The scopes, at least one.</param>
/// <exception cref="ArgumentException">There is no scope, or one is blank or has white space in it.</exception>
[PublicAPI]
public sealed class RequireAnyScopeAttribute(params string[] scopes) : AccessRuleAttribute, IAuthorizationRequirementData
{

    /// <summary>
    ///     The scopes of which the caller needs one.
    /// </summary>
    public IReadOnlyList<string> Scopes { get; } = Checked(scopes);

    /// <inheritdoc />
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new ScopeRequirement(Scopes, All: false)];

    /// <inheritdoc />
    public override string ToString() => Text("RequireAnyScope", Scopes);
}
