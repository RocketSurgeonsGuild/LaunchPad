using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Gives the path parameters of a hand-written endpoint the names its path has. MVC names one after the parameter or property of the
///     action, and routing ignores case, so <c>{id}</c> bound to <c>Id</c> would be documented as a parameter the path doesn't have. A part of
///     the path no parameter of a Minimal API binds, which ASP.NET Core leaves out, is described as the text it is.
/// </summary>
internal sealed class PathParameterFilter : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.IsGenerated() || context.Description.RelativePath is not { } path) return Task.CompletedTask;
        // A Minimal API's path still has its constraints: {id:int}.
        foreach (var name in RoutePatternFactory.Parse(path).Parameters.Select(static it => it.Name))
        {
            var parameter = operation.Parameters?.OfType<OpenApiParameter>().FirstOrDefault(it => it.In is ParameterLocation.Path && string.Equals(it.Name, name, StringComparison.OrdinalIgnoreCase));
            if (parameter is { })
            {
                parameter.Name = name;
                continue;
            }

            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter { Name = name, In = ParameterLocation.Path, Required = true, Schema = new OpenApiSchema { Type = JsonSchemaType.String } });
        }

        return Task.CompletedTask;
    }
}
