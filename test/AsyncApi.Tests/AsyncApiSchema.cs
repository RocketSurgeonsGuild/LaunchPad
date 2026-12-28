using System.Text.Json;

using Json.Schema;

namespace AsyncApi.Tests;

/// <summary>
///     The official JSON schema of an AsyncAPI 3.1 document (<c>Schema/README.md</c> says where it is from).
/// </summary>
internal static class AsyncApiSchema
{
    private static readonly Lazy<JsonSchema> Schema = new(
        static () =>
        {
            using var stream = typeof(AsyncApiSchema).Assembly.GetManifestResourceStream("asyncapi-3.1.0.json")!;
            using var reader = new StreamReader(stream);
            // The file has a copy of JSON Schema's own draft 7 schema in it, which the library's shared registry has already.
            return JsonSchema.FromText(reader.ReadToEnd(), new BuildOptions { SchemaRegistry = new() });
        }
    );

    /// <summary>What is wrong with a document; empty for a valid one.</summary>
    public static IReadOnlyList<string> Errors(string document)
    {
        using var json = JsonDocument.Parse(document);
        var results = Schema.Value.Evaluate(json.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        return  results.IsValid 
            ?   []  
            :   [
            .. ( results.Details ?? [] ).Where(static z => z.Errors is { })
                                       .SelectMany(static z => z.Errors!.Select(error => $"{z.InstanceLocation}: {error.Value} ({z.EvaluationPath})"))
                                       .DefaultIfEmpty("The document is not valid."),
        ];
    }
}
