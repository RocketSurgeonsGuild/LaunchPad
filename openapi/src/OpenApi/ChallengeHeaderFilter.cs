using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Describes the <c>WWW-Authenticate</c> header of a hand-written endpoint that says it answers 401 or 403. A 403 has one only where the
///     endpoint's rules name a scope, which the header then asks for (<see cref="IScopeChallengeMetadata" />).
/// </summary>
internal sealed class ChallengeHeaderFilter : IOpenApiOperationTransformer
{
    private const string Header = "WWW-Authenticate";

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.IsGenerated()) return Task.CompletedTask;
        ResponseHeaders.Add(operation, "401", Header, "The authentication schemes the server accepts.");
        if (NamesScopes(context))
            ResponseHeaders.Add(operation, "403", Header, "The scopes the caller needs, where a missing scope is why the server refused.");
        return Task.CompletedTask;
    }

    // An action's descriptor has the attributes of its method and controller. What MapControllers() or a group adds is on its endpoints alone.
    private static bool NamesScopes(OpenApiOperationTransformerContext context)
    {
        var action = context.Description.ActionDescriptor;
        return action.EndpointMetadata.Any(IsNamed)
         || context.ApplicationServices.GetService<EndpointDataSource>() is { } endpoints
         && endpoints.Endpoints.Any(it => it.Metadata.GetMetadata<ActionDescriptor>() is { } its && its.Id == action.Id && it.Metadata.Any(IsNamed));
    }

    private static bool IsNamed(object metadata) => metadata is IScopeChallengeMetadata { NamesScopes: true };
}
