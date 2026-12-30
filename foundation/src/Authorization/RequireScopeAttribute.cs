using Microsoft.AspNetCore.Authorization;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Only a caller with every scope it names may send the request.
/// </summary>
/// <remarks>
///     Scopes are read from the claims <c>scope</c> and <c>scp</c>, and compared exactly. A caller without any scope claim has the scopes its
///     roles stand for (<see cref="AccessRuleOptions.RoleScopes" />).
/// </remarks>
/// <example>
///     <code>
///     [RequireScope("rockets:write")]
///     public sealed record Request(RocketId Id) : IRequest&lt;Result&gt;;
///     </code>
/// </example>
/// <remarks>
///     Requires every one of these scopes.
/// </remarks>
/// <param name="scopes">The scopes, at least one.</param>
/// <exception cref="ArgumentException">There is no scope, or one is blank or has white space in it.</exception>
[PublicAPI]
public sealed class RequireScopeAttribute(params string[] scopes) : AccessRuleAttribute, IAuthorizationRequirementData
{

    /// <summary>
    ///     The scopes the caller needs, all of them.
    /// </summary>
    public IReadOnlyList<string> Scopes { get; } = Checked(scopes);

    /// <inheritdoc />
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new ScopeRequirement(Scopes, All: true)];

    /// <inheritdoc />
    public override string ToString() => Text("RequireScope", Scopes);
}
