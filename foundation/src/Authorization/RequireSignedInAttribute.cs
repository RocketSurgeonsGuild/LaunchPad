using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Any caller who is signed in may send the request, a service identity too.
/// </summary>
/// <remarks>
///     It isn't ASP.NET Core's default policy. An application whose default policy asks for more than a sign-in, such as a tenant, gives that
///     policy a name and uses <see cref="RequirePolicyAttribute" />.
/// </remarks>
[PublicAPI]
public sealed class RequireSignedInAttribute : AccessRuleAttribute, IAuthorizationRequirementData
{
    /// <inheritdoc />
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new DenyAnonymousAuthorizationRequirement()];

    /// <inheritdoc />
    public override string ToString() => "RequireSignedIn";
}
