using System.Globalization;

using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Rocket.Surgery.LaunchPad.OpenApi;

/// <summary>
///     Gives an action of a hand-written controller the name of its method as its operation ID, where the application gives it none, and
///     each operation of a document an ID of its own, which OpenAPI asks for. Where several would have the ID made here, the name of the
///     controller comes before it, and then a number after it. An ID the application gives stays, but for an endpoint with several verbs, whose
///     operations would all have it: the first keeps it, and the others get their verb after it.
/// </summary>
internal sealed class OperationIdFilter : IOpenApiOperationTransformer, IOpenApiDocumentTransformer
{
    // Kept on the operation and not written: the ID an action got here, and its controller.
    private const string Made = "x-launchpad-operation-id";

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.IsGenerated()
         || !string.IsNullOrWhiteSpace(operation.OperationId)
         || context.Description.ActionDescriptor is not ControllerActionDescriptor action)
        {
            return Task.CompletedTask;
        }

        operation.OperationId = action.ActionName;
        operation.Metadata ??= new Dictionary<string, object>(StringComparer.Ordinal);
        operation.Metadata[Made] = new MadeId(action.ActionName, action.ControllerName);
        return Task.CompletedTask;
    }

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        // Ordered, so that the IDs don't depend on the order the actions were found in.
        var paths = document
                   .Paths
                   .OrderBy(static path => path.Key, StringComparer.Ordinal)
                   .Select(static path => ( path.Value.Operations ?? [] ).OrderBy(static it => it.Key.Method, StringComparer.Ordinal).ToArray())
                   .ToArray();
        var operations = paths.SelectMany(static path => path).Select(static it => it.Value).ToArray();
        var uses = operations.Where(static it => it.OperationId is { }).CountBy(static it => it.OperationId!, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal);
        var taken = operations.Where(it => it.OperationId is { } id && ( MadeHere(it) is null || uses[id] == 1 )).Select(static it => it.OperationId!).ToHashSet(StringComparer.Ordinal);
        foreach (var path in paths)
        {
            var given = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (method, operation) in path)
            {
                if (operation.OperationId is not { } id) continue;
                if (MadeHere(operation) is { } made)
                {
                    if (uses[id] > 1) operation.OperationId = Unique(made.Controller + made.Action);
                }
                // One endpoint, as an application can't give two the same name.
                else if (!given.Add(id))
                {
                    operation.OperationId = Unique(id + char.ToUpperInvariant(method.Method[0]) + method.Method[1..].ToLowerInvariant());
                }
            }
        }

        return Task.CompletedTask;

        string Unique(string id)
        {
            var unique = id;
            for (var number = 2; !taken.Add(unique); number++) unique = id + number.ToString(CultureInfo.InvariantCulture);
            return unique;
        }
    }

    // Null too where a transformer of the application's changed the ID since.
    private static MadeId? MadeHere(OpenApiOperation operation) =>
        operation.Metadata?.TryGetValue(Made, out var value) is true && value is MadeId made && made.Action == operation.OperationId ? made : null;

    private sealed record MadeId(string Action, string Controller);
}
