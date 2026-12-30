using Microsoft.AspNetCore.Authorization;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Only a caller who passes the ASP.NET Core policy of this name may send the request.
/// </summary>
/// <remarks>
///     The policy looks at the caller alone: it gets no resource, so one that expects an <c>HttpContext</c> never passes. A policy that doesn't
///     exist, or that names authentication schemes, refuses the request, and the log says so.
/// </remarks>
[PublicAPI]
public sealed class RequirePolicyAttribute : AccessRuleAttribute, IAuthorizeData
{
    /// <summary>
    ///     Requires a policy.
    /// </summary>
    /// <param name="policy">The name the application registered the policy with.</param>
    /// <exception cref="ArgumentException">The name is blank, which ASP.NET Core would read as its default policy.</exception>
    public RequirePolicyAttribute(string policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);
        Policy = policy;
    }

    /// <summary>
    ///     The name of the policy.
    /// </summary>
    public string Policy { get; }

    // ASP.NET Core's interface has setters, and settings the mediator can't check. If the attribute offered them, someone would set them and
    // nothing would ask.
    string? IAuthorizeData.Policy { get => Policy; set => throw NotHere(); }
    string? IAuthorizeData.Roles { get => null; set => throw NotHere(); }
    string? IAuthorizeData.AuthenticationSchemes { get => null; set => throw NotHere(); }

    /// <inheritdoc />
    public override string ToString() => Text("RequirePolicy", [Policy]);

    private static NotSupportedException NotHere() => new("An access rule names a policy and nothing else, and never changes. Put roles in the policy.");
}
