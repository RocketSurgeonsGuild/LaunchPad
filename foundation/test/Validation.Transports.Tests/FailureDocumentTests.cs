using System.Text.Json.Nodes;

using Microsoft.AspNetCore.TestHost;

namespace Validation.Transports.Tests;

/// <summary>The OpenAPI document says of each answer to a rejected request that its <c>errors</c> has the failures of each member.</summary>
public class FailureDocumentTests
{
    private const string Component = "#/components/schemas/";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments("minimal", "ProblemDetails")]
    [Arguments("controller", "ValidationProblemDetails")]
    public async Task Should_Describe_The_Cases_Of_A_Response(string host, string unreadable)
    {
        var document = await Document();
        var responses = Responses(document, $"/api/{host}-flights/plan");

        await References(Schema(responses, "422")["oneOf"]!).Should().BeEquivalentTo(["UnprocessableEntityProblem"]);
        await ElementOfErrors(document, "UnprocessableEntityProblem").Should().BeEqualTo(Component + "ValidationError");

        // The endpoint answers 400 itself too, for a body it can't read, with a problem that has no case.
        await References(Schema(responses, "400")["anyOf"]!).Should().BeEquivalentTo(["InvalidProblem", unreadable], CollectionOrdering.Matching);
        await ElementOfErrors(document, "InvalidProblem").Should().BeEqualTo(Component + "ValidationError");
        await document["components"]!["schemas"]!["InvalidProblem"]!["allOf"]![0]!["$ref"]!.GetValue<string>().Should().BeEqualTo(Component + "ProblemDetails");

        var failure = document["components"]!["schemas"]!["ValidationError"]!["properties"]!.AsObject().Select(static z => z.Key);
        await failure.Should().BeEquivalentTo(["code", "message", "arguments"]);
    }

    // A stream, an operation without a response, and one whose response has no case for the failures.
    [Test]
    [MatrixDataSource]
    public async Task Should_Describe_The_Failures_That_Are_Thrown(
        [Matrix("minimal", "controller")] string host,
        [Matrix("-flights/track", "-flights/abort", "/rename", "/fuel", "/paint", "/scrap")] string operation
    )
    {
        var document = await Document();

        await Schema(Responses(document, $"/api/{host}{operation}"), "422")["$ref"]!.GetValue<string>().Should().BeEqualTo(Component + "ValidationFailedProblemDetails");
        await ElementOfErrors(document, "ValidationFailedProblemDetails").Should().BeEqualTo(Component + "ValidationError");
    }

    [Test]
    [Arguments("minimal")]
    [Arguments("controller")]
    public async Task Should_Describe_No_Thrown_Failures_Of_A_Request_Without_Rules(string host) =>
        await References(Schema(Responses(await Document(), $"/api/{host}-flights/book"), "422")["oneOf"]!).Should().BeEquivalentTo(["UnprocessableEntityProblem"]);

    private static async Task<JsonObject> Document()
    {
        await using var app = await InvalidRequestTests.Start();
        return ( await app.GetTestClient().GetFromJsonAsync<JsonObject>(new Uri("openapi/internal.json", UriKind.Relative), Cancellation) )!;
    }

    private static JsonNode Responses(JsonObject document, string path) => document["paths"]![path]!["post"]!["responses"]!;

    private static JsonNode Schema(JsonNode responses, string status) => responses[status]!["content"]!["application/problem+json"]!["schema"]!;

    private static IEnumerable<string> References(JsonNode schemas) => schemas.AsArray().Select(static z => z!["$ref"]!.GetValue<string>()[Component.Length..]);

    // What the errors of a schema have for each member: a case adds them to the problem details, as the second of its allOf.
    private static string ElementOfErrors(JsonObject document, string schema)
    {
        var described = document["components"]!["schemas"]![schema]!;
        var errors = ( described["allOf"]?[1] ?? described )["properties"]!["errors"]!;
        return errors["additionalProperties"]!["items"]!["$ref"]!.GetValue<string>();
    }
}
