using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Stops an application whose endpoint has access rules and allows anonymous callers too. ASP.NET Core lets one <c>AllowAnonymous</c>, on
///     the endpoint, its method, its controller or a group around it, turn everything else off, without a word.
/// </summary>
/// <remarks>
///     It reads the endpoints once, when the application starts, which is when ASP.NET Core stops taking those that <c>Map</c> methods add. A data
///     source of the application's own that changes its endpoints later isn't checked again.
/// </remarks>
internal sealed class AnonymousEndpointCheck : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);
        Check(app.ApplicationServices.GetService<EndpointDataSource>()?.Endpoints ?? []);
    };

    private static void Check(IEnumerable<Endpoint> endpoints)
    {
        var open = endpoints.Where(it => it.Metadata.GetMetadata<IAllowAnonymous>() is { } && IsGuarded(it)).Select(it => it.DisplayName ?? it.ToString()).Distinct().ToList();
        if (open.Count == 0) return;
        throw new InvalidOperationException(
            $"These endpoints have the access rules of a request, and allow anonymous callers as well, so ASP.NET Core would ask no rule: {string.Join(", ", open)}. "
          + "Take AllowAnonymous() or [AllowAnonymous] off the endpoint, its method, its controller and the groups around it, or [RequireAccessOf] off the endpoint."
        );
    }

    // A request that anyone may send has nothing to turn off.
    private static bool IsGuarded(Endpoint endpoint) =>
        endpoint.Metadata.Any(it => it is AccessRuleAttribute)
     || endpoint.Metadata.OfType<IAuthorizationRequirementData>()
                .SelectMany(it => it.GetRequirements())
                .OfType<AccessRequirement>()
                .Any(it => it.Rules is not { IsOpen: true, Rules.Count: 0, Foreign: null, Misplaced: null });
}
