using Microsoft.AspNetCore.Authorization;

using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Lets a caller use an endpoint only when they may send a request of this type: the access rules of the request are checked at the endpoint,
///     before anything of the call is read. Put it on a controller's action, a method of a gRPC service or of a SignalR hub, or a Minimal API
///     handler; <see cref="AccessEndpointConventionBuilderExtensions" /> does the same for an endpoint that is mapped.
/// </summary>
/// <remarks>
///     <para>
///         It guards the endpoint and not the request, which the mediator checks again when it is sent. A refusal is answered as the
///         <c>Unauthorized</c> or <c>Forbidden</c> case of a union response is, with the scopes in <c>WWW-Authenticate</c>.
///     </para>
///     <para>
///         The rules are added to what else guards the endpoint. An application doesn't start when the endpoint, its controller or its group also
///         allows anonymous callers, for which ASP.NET Core would turn the rules off.
///     </para>
///     <para>A request with no access rule lets nobody in, unless it says <see cref="AllowAnonymousRequestAttribute" />.</para>
/// </remarks>
/// <typeparam name="TRequest">The request.</typeparam>
[PublicAPI]
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireAccessOfAttribute<TRequest> : Attribute, IAuthorizationRequirementData, IScopeChallengeMetadata
{
    /// <inheritdoc />
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new AccessRequirement(typeof(TRequest), AccessRules.Of<TRequest>())];

    // As AccessResultHandler does for a refusal.
    bool IScopeChallengeMetadata.NamesScopes => AccessRules.Of<TRequest>().Rules.Any(static it => it is RequireScopeAttribute or RequireAnyScopeAttribute);

    /// <inheritdoc />
    public override string ToString() => $"RequireAccessOf<{typeof(TRequest).FullName}>";
}
