using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Describes the <c>Location</c> header of a hand-written endpoint that says it answers 201.
/// </summary>
internal sealed class LocationHeaderFilter : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (!context.IsGenerated()) ResponseHeaders.Add(operation, "201", "Location", "The location of what was created.");
        return Task.CompletedTask;
    }
}
