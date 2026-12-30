using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Authorization;

/// <summary>
///     Who background work is: a name and the scopes it has. Open a service scope with one, and the requests sent in that scope are the service's.
/// </summary>
/// <remarks>
///     <para>
///         LaunchPad never uses one by itself. A request without a user is refused, and work that does more than its user may says so in the line
///         that opens its scope.
///     </para>
///     <para>
///         Nothing verifies the name: it is the application's own code speaking for itself. Don't open a scope with one for a call that comes from
///         outside, or every caller gets the rights of the service.
///     </para>
/// </remarks>
/// <example>
///     <code>
///     await using var scope = scopes.CreateAsyncScope(new ServiceIdentity("launch-watcher", "rockets:read"));
///     await scope.ServiceProvider.GetRequiredService&lt;ISender&gt;().Send(new ListRockets.Request(), cancellationToken);
///     </code>
/// </example>
[PublicAPI]
public sealed class ServiceIdentity
{
    /// <summary>
    ///     A service identity.
    /// </summary>
    /// <param name="name">Its name, which the log shows as <c>service:{name}</c>.</param>
    /// <param name="scopes">The scopes it has. Without any it may send what asks for a signed-in caller only.</param>
    /// <exception cref="ArgumentException">The name is blank, or a scope is blank or has white space in it.</exception>
    public ServiceIdentity(string name, params string[] scopes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(scopes);
        foreach (var scope in scopes) ScopeNames.Require(scope, nameof(scopes));
        Name = name;
        Scopes = [.. scopes];
    }

    /// <summary>
    ///     The name of the service.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     The scopes it has. A role among its <see cref="Claims" /> adds none.
    /// </summary>
    public IReadOnlyList<string> Scopes { get; }

    /// <summary>
    ///     What else a policy can ask it for. There is nothing by default.
    /// </summary>
    /// <exception cref="ArgumentException">One of them is a scope claim: the scopes are <see cref="Scopes" />.</exception>
    public IReadOnlyList<Claim> Claims
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.FirstOrDefault(CallerClaims.IsScope) is { } scope) throw new ArgumentException($"Name the scopes of a service identity in its constructor, and not in a claim \"{scope.Type}\".", nameof(value));
            field = [.. value];
        }
    } = [];
}

/// <summary>
///     A service identity as a caller. It is a type of its own so that nothing a user's token says can be taken for one.
/// </summary>
internal sealed class ServicePrincipal(ServiceIdentity service) : ClaimsPrincipal(IdentityOf(service))
{
    public string ServiceName { get; } = service.Name;

    private static ClaimsIdentity IdentityOf(ServiceIdentity service) =>
        new(
            [
                // Before the claims of the application, as the first of a type counts.
                new(ClaimTypes.NameIdentifier, $"service:{service.Name}"),
                new(ClaimTypes.Name, service.Name),
                // Also when it is empty: it rules out what a role would stand for.
                new("scope", string.Join(' ', service.Scopes)),
                .. service.Claims,
            ],
            nameof(ServiceIdentity)
        );
}
