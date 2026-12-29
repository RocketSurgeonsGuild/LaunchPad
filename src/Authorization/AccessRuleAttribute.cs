namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     States who may send a request. It is the base of <see cref="RequireScopeAttribute" />, <see cref="RequireAnyScopeAttribute" />,
///     <see cref="RequirePolicyAttribute" /> and <see cref="RequireSignedInAttribute" />.
/// </summary>
/// <remarks>
///     <para>
///         The rules of a request are stacked and all of them must pass, those of its base classes too. Every rule needs a caller who is signed
///         in. A request that states none is refused, unless it says <see cref="AllowAnonymousRequestAttribute" />.
///     </para>
///     <para>
///         A rule is also a type of ASP.NET Core's authorization (<c>IAuthorizationRequirementData</c>, or <c>IAuthorizeData</c> for a policy),
///         and <c>IAuthorizationService</c> decides whether it is met.
///     </para>
/// </remarks>
[PublicAPI]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
public abstract class AccessRuleAttribute : Attribute
{
    private protected AccessRuleAttribute() { }

    /// <summary>
    ///     The rule as it is written on the request, which the log and the metrics of a refusal name.
    /// </summary>
    /// <returns>The rule.</returns>
    public abstract override string ToString();

    // The scopes of a rule, copied: the array belongs to whoever wrote the attribute, and a rule never changes.
    private protected static IReadOnlyList<string> Checked(string[] scopes)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        if (scopes.Length == 0) throw new ArgumentException("Name at least one scope. A rule without any would let nobody in, or everybody.", nameof(scopes));
        foreach (var scope in scopes) ScopeNames.Require(scope, nameof(scopes));
        return Array.AsReadOnly([.. scopes]);
    }

    private protected static string Text(string rule, IEnumerable<string> names) => $"{rule}({string.Join(", ", names.Select(name => $"\"{name}\""))})";
}
