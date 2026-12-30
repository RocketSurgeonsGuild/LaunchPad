using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Authorization;

internal sealed class ScopeRequirementHandler(IOptions<AccessRuleOptions> options) : AuthorizationHandler<ScopeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        var scopes = CallerClaims.Scopes(context.User, options.Value.RoleScopes);
        // Of no scopes All is true and Any isn't. An attribute never has none.
        var met = requirement.Scopes.Count > 0 && ( requirement.All ? requirement.Scopes.All(scopes.Contains) : requirement.Scopes.Any(scopes.Contains) );
        if (met) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
