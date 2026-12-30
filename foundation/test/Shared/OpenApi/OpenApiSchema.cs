using System.Text.Json;
using Corvus.Text.Json.Validator;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     The official JSON schemas of an OpenAPI document (<c>Schema/README.md</c> says where they are from), Schema Objects included.
/// </summary>
internal static class OpenApiSchema
{
    // schema-base is the schema of a document whose Schema Objects are in OpenAPI's own dialect, the one a document has unless it names another.
    private static readonly Lazy<JsonSchema> V32 = new(
        static () => Load(
            "openapi-3.2-schema-base.json",
            new("https://spec.openapis.org/oas/3.2/schema/2026-11-12", File("openapi-3.2-schema.json")),
            new("https://spec.openapis.org/oas/3.2/dialect/2026-02-26", File("openapi-3.2-dialect.json")),
            new("https://spec.openapis.org/oas/3.2/meta/2026-02-26", File("openapi-3.2-meta.json"))
        )
    );

    private static readonly Lazy<JsonSchema> V30 = new(static () => Load("openapi-3.0-schema.json"));

    /// <summary>What is wrong with a document, by the schema of the OpenAPI version it says it is; empty for a valid one.</summary>
    public static IReadOnlyList<string> Errors(string document)
    {
        using var json = JsonDocument.Parse(document);
        var version = json.RootElement.GetProperty("openapi").GetString()!;
        return version switch
        {
            _ when version.StartsWith("3.2.", StringComparison.Ordinal) => V32.Value.Errors(document),
            _ when version.StartsWith("3.0.", StringComparison.Ordinal) => V30.Value.Errors(document),
            _ => [$"/openapi: There is no schema for OpenAPI {version} in foundation/test/Shared/OpenApi/Schema."],
        };
    }

    /// <summary>
    ///     Checks every document a running application registered. Their names are <paramref name="expected" />, in order and separated by
    ///     commas, so a test can't pass because it found no documents.
    /// </summary>
    public static async Task Check(HttpClient client, IServiceProvider services, string expected, CancellationToken cancellationToken)
    {
        // AddOpenApi(name) configures the document's options by name, the only public trace of a document in the services.
        string[] names =
        [
            .. services
              .GetServices<IConfigureOptions<OpenApiOptions>>()
              .OfType<ConfigureNamedOptions<OpenApiOptions>>()
              .Select(static z => z.Name)
              .OfType<string>()
              .Where(static z => z.Length > 0)
              .Distinct(StringComparer.Ordinal)
              .Order(StringComparer.Ordinal),
        ];
        await string.Join(", ", names).Should().BeEqualTo(expected);

        var errors = new List<string>();
        foreach (var name in names)
        {
            var document = await client.GetStringAsync(new Uri($"/openapi/{name}.json", UriKind.Relative), cancellationToken);
            errors.AddRange(Errors(document).Select(error => $"{name}{error}"));
        }

        await errors.Should().BeEmpty();
    }

    // A file refers only to the others and to JSON Schema's own, which Corvus has, so nothing is fetched. A format such as uri is checked, not only noted.
    private static JsonSchema Load(string file, params AdditionalSchemaFile[] references) =>
        JsonSchema.FromFile(File(file), new(references, allowFileSystemAndHttpResolution: false, alwaysAssertFormat: true));

    private static string File(string name) => Path.Combine(AppContext.BaseDirectory, "OpenApiSchema", name);
}
