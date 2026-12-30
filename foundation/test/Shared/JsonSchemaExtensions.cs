using Corvus.Text.Json;
using Corvus.Text.Json.Validator;

namespace Rocket.Surgery.LaunchPad.Tests;

internal static class JsonSchemaExtensions
{
    /// <summary>What is wrong with a document, each error with the place in the document first; empty for a valid one.</summary>
    public static IReadOnlyList<string> Errors(this JsonSchema schema, string document)
    {
        using var collector = JsonSchemaResultsCollector.Create(JsonSchemaResultsLevel.Detailed);
        if (schema.Validate(document, collector))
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
