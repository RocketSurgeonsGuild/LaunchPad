using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

using Rocket.Surgery.LaunchPad.AspNetCore.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

internal class OperationMediaTypesFilter : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.IsGenerated()) return Task.CompletedTask;
        foreach (var response in operation.Responses?.Values ?? Enumerable.Empty<IOpenApiResponse>())
        {
            RemoveMediaTypes(response.Content);
        }

        RemoveMediaTypes(operation.RequestBody?.Content);
        DescribeUpload(operation, context.Description);
        return Task.CompletedTask;
    }

    // Where an action doesn't say what it consumes, ASP.NET Core describes a form bound to a class as URL encoded, even one with a file in it,
    // which only multipart/form-data carries.
    private static void DescribeUpload(OpenApiOperation operation, ApiDescription description)
    {
        if (description.SupportedRequestFormats.Count > 0 || !description.ParameterDescriptions.Any(static z => FileTypes.IsUpload(z.Type))) return;
        if (operation.RequestBody?.Content is { } content && content.Remove("application/x-www-form-urlencoded", out var form)) content["multipart/form-data"] = form;
    }

    private static void RemoveMediaTypes<TMediaType>(IDictionary<string, TMediaType>? content)
    {
        if (content is null)
        {
            return;
        }

        foreach (var mediaType in content.Keys.Where(IsRemovedMediaType).ToArray())
        {
            content.Remove(mediaType);
        }
    }

    private static bool IsRemovedMediaType(string mediaType) =>
        mediaType == "text/plain" || mediaType.Contains("patch", StringComparison.OrdinalIgnoreCase);
}
