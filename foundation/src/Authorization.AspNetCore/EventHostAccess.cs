using System.ComponentModel;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Guards the endpoint of an event host with the access rules on its class. The code LaunchPad's analyzer writes for the host calls it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class EventHostAccess
{
    /// <summary>
    ///     Lets a client connect only when it meets the access rules of the event host, beside whatever else guards the endpoint. It does nothing
    ///     for a host without a rule.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="eventHost">The class of the event host. It is static, so it can't be a type argument.</param>
    public static void RequireAccess(IEndpointConventionBuilder endpoint, Type eventHost)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(eventHost);
        // The generated code calls this for every host, as a generator doesn't see an attribute that another one writes.
        var rules = AccessRules.Read(eventHost);
        if (rules is { Rules.Count: 0, Foreign: null, Misplaced: null }) return;

        endpoint.WithMetadata(new HostRules(eventHost, rules));
        // Nothing behind the endpoint asks again, as the mediator does for a request, so this doesn't rely on what the joint registers.
        endpoint.Finally(
            static builder =>
            {
                if (EndpointGuardCheck.Problem(builder.DisplayName, builder.Metadata) is { } problem) EndpointGuardCheck.Throw([problem]);
                if (builder.RequestDelegate is not { } connect) return;

                // What a group adds last comes after this, so a call looks at what the endpoint has in the end.
                builder.RequestDelegate = context =>
                {
                    if (context.GetEndpoint() is { } endpoint && EndpointGuardCheck.Problem(endpoint) is { } problem) EndpointGuardCheck.Throw([problem]);
                    return connect(context);
                };
            }
        );
    }

    private sealed class HostRules(Type host, AccessRules rules) : IAuthorizationRequirementData, IScopeChallengeMetadata
    {
        private readonly AccessRequirement _requirement = new(host, rules);

        public IEnumerable<IAuthorizationRequirement> GetRequirements() => [_requirement];

        // As AccessResultHandler does for a refusal.
        bool IScopeChallengeMetadata.NamesScopes => rules.Rules.Any(static it => it is RequireScopeAttribute or RequireAnyScopeAttribute);

        public override string ToString() => $"RequireAccess({host.FullName})";
    }
}
