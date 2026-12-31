using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Stops an application that has the access rules of a request where ASP.NET Core wouldn't ask them, and wouldn't say so either.
/// </summary>
/// <remarks>
///     It reads the endpoints once, when the application starts. <see cref="EndpointGuardPolicy" /> finds those that are added later.
/// </remarks>
internal sealed class EndpointGuardCheck : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        next(app);
        var endpoints = app.ApplicationServices.GetService<EndpointDataSource>()?.Endpoints ?? [];
        Throw([.. endpoints.Select(Problem).Concat(WithoutEndpointRouting(app.ApplicationServices, endpoints)).OfType<string>().Distinct()]);
    };

    public static void Throw(IReadOnlyCollection<string> problems)
    {
        if (problems.Count > 0) throw new InvalidOperationException($"The access rules of a request or an event host are on an endpoint where nothing would ask them. {string.Join(" ", problems)}");
    }

    /// <summary>Why ASP.NET Core wouldn't ask the rules of an endpoint, or null.</summary>
    public static string? Problem(Endpoint endpoint) => IsGuarded(endpoint.Metadata) ? Problem(endpoint.DisplayName ?? endpoint.ToString(), endpoint.Metadata) : null;

    /// <summary>Why ASP.NET Core wouldn't ask the rules of an endpoint that has some, or null.</summary>
    public static string? Problem(string? name, IEnumerable<object> metadata)
    {
        // One of them, on the endpoint, its method, its controller or a group around it, turns everything else off.
        if (metadata.OfType<IAllowAnonymous>().Any())
        {
            return $"{name} allows anonymous callers as well: take AllowAnonymous() or [AllowAnonymous] off the endpoint, its method, its controller and the groups around it, or the rules off the endpoint.";
        }

        // Routing puts the page or the action in its place, with the metadata of that one alone.
        return metadata.OfType<IDynamicEndpointMetadata>().Any(it => it.IsDynamic)
            ? $"{name} is replaced with the page or the action it leads to: put the rules on that one."
            : null;
    }

    // UseMvc() runs an action without an endpoint. MVC asks an [Authorize] there, and no requirement that comes from another attribute.
    private static IEnumerable<string> WithoutEndpointRouting(IServiceProvider services, IReadOnlyList<Endpoint> endpoints)
    {
        if (services.GetService<IActionDescriptorCollectionProvider>() is not { } actions || services.GetRequiredService<IOptions<MvcOptions>>().Value.EnableEndpointRouting) return [];
        var routed = endpoints.Select(it => it.Metadata.GetMetadata<ActionDescriptor>()?.Id).ToHashSet(StringComparer.Ordinal);
        return actions.ActionDescriptors.Items
                      .Where(it => !routed.Contains(it.Id) && IsGuarded(it.EndpointMetadata))
                      .Select(it => $"{it.DisplayName} has no endpoint, as EnableEndpointRouting is false: map it with MapControllers().");
    }

    // A request that anyone may send has nothing to turn off.
    private static bool IsGuarded(IEnumerable<object> metadata) =>
        metadata.Any(it => it is AccessRuleAttribute
                      || it is IAuthorizationRequirementData data
                      && data.GetRequirements().OfType<AccessRequirement>().Any(its => its.Rules is not { IsOpen: true, Rules.Count: 0, Foreign: null, Misplaced: null })
        );
}

/// <summary>
///     Fails a call to an endpoint that was added once the application had started, and that <see cref="EndpointGuardCheck" /> would have stopped it for.
/// </summary>
internal sealed class EndpointGuardPolicy : MatcherPolicy, IEndpointSelectorPolicy
{
    // Before the policies that replace an endpoint.
    public override int Order => int.MinValue;

    public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) => endpoints.Any(it => EndpointGuardCheck.Problem(it) is { });

    public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
    {
        for (var index = 0; index < candidates.Count; index++)
        {
            if (candidates.IsValidCandidate(index) && EndpointGuardCheck.Problem(candidates[index].Endpoint) is { } problem) EndpointGuardCheck.Throw([problem]);
        }

        return Task.CompletedTask;
    }
}
