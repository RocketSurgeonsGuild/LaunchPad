namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     The scopes that roles stand for (<see cref="AccessRuleOptions.RoleScopes" />).
/// </summary>
[PublicAPI]
public sealed class RoleScopes
{
    private readonly Dictionary<string, HashSet<string>> _scopes = [with(StringComparer.Ordinal)];

    internal RoleScopes() { }

    internal bool IsEmpty => _scopes.Count == 0;

    /// <summary>
    ///     Lets a role stand for scopes, beside the ones it stands for already.
    /// </summary>
    /// <param name="role">The role, compared exactly.</param>
    /// <param name="scopes">The scopes, at least one.</param>
    /// <returns>The list, for the next role.</returns>
    /// <exception cref="ArgumentException">The role is blank, there is no scope, or a scope is blank or has white space in it.</exception>
    public RoleScopes Add(string role, params string[] scopes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentNullException.ThrowIfNull(scopes);
        if (scopes.Length == 0) throw new ArgumentException($"Name the scopes the role {role} stands for.", nameof(scopes));
        foreach (var scope in scopes) ScopeNames.Require(scope, nameof(scopes));

        if (!_scopes.TryGetValue(role, out var known)) _scopes[role] = known = [with(StringComparer.Ordinal)];
        known.UnionWith(scopes);
        return this;
    }

    internal IEnumerable<string> Of(string role) => _scopes.TryGetValue(role, out var scopes) ? scopes : [];
}
