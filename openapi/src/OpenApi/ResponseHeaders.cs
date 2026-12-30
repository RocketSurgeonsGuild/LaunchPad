using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

internal static class ResponseHeaders
{
    /// <summary>Describes a header of an answer the operation has, unless something described it already.</summary>
    public static void Add(OpenApiOperation operation, string status, string name, string description)
    {
        if (operation.Responses?.TryGetValue(status, out var value) is not true || value is not OpenApiResponse response) return;
        // Microsoft.OpenApi leaves the headers null until one is added
        response.Headers ??= new Dictionary<string, IOpenApiHeader>(StringComparer.Ordinal);
        if (response.Headers.Keys.Contains(name, StringComparer.OrdinalIgnoreCase)) return;
        response.Headers[name] = new OpenApiHeader { Schema = new OpenApiSchema { Type = JsonSchemaType.String }, Description = description };
    }
}
