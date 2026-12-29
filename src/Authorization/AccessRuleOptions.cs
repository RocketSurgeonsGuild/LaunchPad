namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     How access rules are checked.
/// </summary>
[PublicAPI]
public sealed class AccessRuleOptions
{
    /// <summary>
    ///     What roles stand for. It is empty by default.
    /// </summary>
    /// <remarks>
    ///     It counts only for a caller without any scope claim. Some token issuers leave that claim out when a client asked for no scope: a
    ///     user's token without scopes then has everything the user's roles stand for. Don't use the list where the issuer does that and users
    ///     have the listed roles.
    /// </remarks>
    /// <example>
    ///     <code>services.Configure&lt;AccessRuleOptions&gt;(options => options.RoleScopes.Add("Rockets.Operator", "rockets:read", "rockets:write"));</code>
    /// </example>
    public RoleScopes RoleScopes { get; } = new();
}
