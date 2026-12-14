using Microsoft.AspNetCore.OpenApi;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>The OpenAPI document the HTTP test client is generated from.</summary>
internal static class FixtureOpenApi
{
    /// <summary>
    ///     OpenAPI 3.0, which every client generator reads; and nested types (<c>CreateRocket.Request</c>) named with their container, or every nested <c>Request</c>
    ///     would be one <c>Request</c> schema. It lists every operation: each generated one also has the document of its audience and version.
    /// </summary>
    public static IServiceCollection AddFixtureOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(
            options =>
            {
                options.OpenApiVersion = OpenApi.OpenApiSpecVersion.OpenApi3_0;
                // Every operation, whatever its audience and version: the test client calls them all.
                options.ShouldInclude = static _ => true;
                options.CreateSchemaReferenceId = type => type.Type.DeclaringType is { } outer && !type.Type.IsGenericType
                    ? outer.Name + type.Type.Name
                    : OpenApiOptions.CreateDefaultSchemaReferenceId(type);
            }
        );
}
