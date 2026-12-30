extern alias keryxserver;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     The documents of the generated servers are what the official schema says an OpenAPI document is, Schema Objects included. The <c>v1</c>
///     document is OpenAPI 3.0, which the client generators read; the others are OpenAPI 3.2.
/// </summary>
public class OpenApiSchemaTests
{
    [Test]
    [MatrixDataSource]
    public async Task Should_Match_The_Official_Schema([Matrix(false, true)] bool controllers, [Matrix(false, true)] bool versioned, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: versioned, unions: true);
        using var http = server.GetTestClient();

        await OpenApiSchema.Check(http, server.Services, "internal, internal-v1, internal-v2, private, public, v1", cancellationToken);
    }

    // A schema that accepts everything would pass the test above.
    [Test]
    // OpenAPI 3.0, whose schema says only that a Schema Object is neither a schema nor a reference
    [Arguments("v1", "info/version", null, "/info/version")]
    [Arguments("v1", "infos", "misspelled", "")]
    [Arguments("v1", "components/schemas/ProblemDetails/type", "strin", "/components/schemas/ProblemDetails")]
    // OpenAPI 3.2
    [Arguments("internal", "info/version", null, "/info/version")]
    [Arguments("internal", "infos", "misspelled", "/infos")]
    [Arguments("internal", "paths/~1api~1rockets/post/operationID", "misspelled", "/paths/~1api~1rockets/post/operationID")]
    [Arguments("internal", "components/schemas/ProblemDetails/type", "strin", "/components/schemas/ProblemDetails/type")]
    [Arguments("internal", "components/schemas/ProblemDetails/minProperties", "one", "/components/schemas/ProblemDetails/minProperties")]
    public async Task Should_Find_What_Is_Wrong_With_A_Document(string name, string path, string? value, string location, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(unions: true);
        using var http = server.GetTestClient();
        var document = JsonNode.Parse(await http.GetStringAsync(new Uri($"openapi/{name}.json", UriKind.Relative), cancellationToken))!;
        await OpenApiSchema.Errors(document.ToJsonString()).Should().BeEmpty();

        var names = path.Split('/');
        var parent = names[..^1].Aggregate(document, static (node, name) => node[name.Replace("~1", "/", StringComparison.Ordinal)]!).AsObject();
        if (value is null) parent.Remove(names[^1]);
        else parent[names[^1]] = value;

        await OpenApiSchema.Errors(document.ToJsonString()).Any(z => z.StartsWith($"{location}: ", StringComparison.Ordinal)).Should().BeTrue();
    }
}
