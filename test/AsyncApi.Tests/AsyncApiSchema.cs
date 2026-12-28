using Corvus.Text.Json;
using Corvus.Text.Json.Validator;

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
            // The file holds every schema it refers to, so nothing is fetched. A format such as uri is checked, not only noted.
            return JsonSchema.FromStream(stream, options: new JsonSchema.Options(allowFileSystemAndHttpResolution: false, alwaysAssertFormat: true));
        }
    );

    /// <summary>What is wrong with a document; empty for a valid one.</summary>
    public static IReadOnlyList<string> Errors(string document)
    {
        using var collector = JsonSchemaResultsCollector.Create(JsonSchemaResultsLevel.Detailed);
        if (Schema.Value.Validate(document, collector))
        {
            return [];
        }

        var errors = new List<string>();
        foreach (var result in collector.EnumerateResults())
        {
            if (!result.IsMatch)
            {
                errors.Add($"{result.GetDocumentEvaluationLocationText()}: {result.GetMessageText()} ({result.GetSchemaEvaluationLocationText()})");
            }
        }

        return errors.Count > 0 ? errors : ["The document is not valid."];
    }
}
