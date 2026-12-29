using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     The access rules of a request, as one requirement of an endpoint.
/// </summary>
internal sealed record AccessRequirement(Type Request, AccessRules Rules) : IAuthorizationRequirement
{
    public override string ToString() => $"the access rules of {Request.FullName}";
}

/// <summary>
///     Checks the access rules of a request for the user ASP.NET Core signed in, as the mediator does.
/// </summary>
/// <remarks>
///     It is made in the scope of the call, and asks for the guard only when it runs: the guard uses <see cref="IAuthorizationService" />, which
///     needs every handler, this one too.
/// </remarks>
internal sealed class AccessRequirementHandler(IServiceProvider services) : AuthorizationHandler<AccessRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AccessRequirement requirement)
    {
        var refusal = await services.GetRequiredService<AccessGuard>().CheckEndpointAsync(requirement.Request, requirement.Rules, context.User).ConfigureAwait(false);
        // An explicit failure: a handler of the application's own that lets somebody pass every requirement was asked for each rule already.
        if (refusal is null) context.Succeed(requirement);
        else context.Fail(new AccessFailureReason(this, refusal));
    }
}

/// <summary>
///     Why the access rules of an endpoint refused a call.
/// </summary>
internal sealed class AccessFailureReason(IAuthorizationHandler handler, AccessRefusal refusal) : AuthorizationFailureReason(handler, refusal.Reason)
{
    public AccessRefusal Refusal { get; } = refusal;
}
