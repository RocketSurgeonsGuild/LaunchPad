using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Describes every stream and file result as the binary string ASP.NET Core describes only some of them as
///     (<see cref="Microsoft.AspNetCore.Mvc.FileContentResult" />, but not <see cref="Microsoft.AspNetCore.Mvc.FileResult" />), a collection of
///     uploads as an array of them, and a form read as <see cref="IFormCollection" /> as an object of any fields.
/// </summary>
internal sealed class FileSchemaFilter : IOpenApiSchemaTransformer
{
    public async Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(IFormCollection)) Describe(schema, JsonSchemaType.Object, null);
        else if (FileTypes.IsFile(type)) Describe(schema, JsonSchemaType.String | ( schema.Type & JsonSchemaType.Null ?? default ), "binary");
        // The schema exporter leaves the items out: their converter (FileTypes) says nothing about them.
        else if (FileTypes.IsUpload(type) && schema.Items is null) schema.Items = await context.GetOrCreateSchemaAsync(typeof(IFormFile), null, cancellationToken).ConfigureAwait(false);
    }

    // The members are there when the application's own resolver describes the type.
    private static void Describe(OpenApiSchema schema, JsonSchemaType type, string? format)
    {
        schema.Type = type;
        schema.Format = format;
        schema.Properties = null;
        schema.Required = null;
        schema.Items = null;
    }
}
