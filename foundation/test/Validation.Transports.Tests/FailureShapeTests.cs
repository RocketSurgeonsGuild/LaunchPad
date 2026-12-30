using System.Net;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.TestHost;

namespace Validation.Transports.Tests;

/// <summary>
///     A client reads what is wrong with its request in one form, whatever the operation answers with: <c>errors</c> has the path of each member,
///     and there each failure with its code and message, in the order the rules ran. What the client sent is not sent back.
/// </summary>
public class FailureShapeTests
{
    private static readonly object InvalidFlight = new { name = "x", stages = new[] { new { thrust = 0 } } };

    private const string Failures = """
        {
            "Name": [
                { "code": "MinLength", "message": "Name must be at least 3 characters long", "arguments": { "Name": "Name", "Min": "3" } },
                { "code": "Matches", "message": "Name is not in the expected format", "arguments": { "Name": "Name" } }
            ],
            "Stages[0].Thrust": [
                { "code": "GreaterThan", "message": "Thrust must be greater than 0", "arguments": { "Name": "Thrust", "Other": "0" } }
            ],
            "": [
                { "code": "TooFewStages", "message": "A flight needs two stages", "arguments": { "Name": "" } }
            ]
        }
        """;

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // plan answers with the case of its union, track streams and abort has no response: the exception handler answers for those two.
    [Test]
    [MatrixDataSource]
    public async Task Should_List_The_Failures_The_Same_Way([Matrix("minimal", "controller")] string host, [Matrix("plan", "track", "abort")] string operation)
    {
        var (status, problem) = await Send($"api/{host}-flights/{operation}", InvalidFlight);

        await status.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await problem["errors"]!.ToJsonString().Should().BeEqualTo(JsonNode.Parse(Failures)!.ToJsonString());
    }

    [Test]
    [Arguments("minimal", false, HttpStatusCode.UnprocessableEntity, """{"Name":[{"code":"Taken","message":"The flight is booked","arguments":{}}]}""")]
    [Arguments("controller", false, HttpStatusCode.UnprocessableEntity, """{"Name":[{"code":"Taken","message":"The flight is booked","arguments":{}}]}""")]
    [Arguments("minimal", true, HttpStatusCode.BadRequest, """{"Name":[{"code":"Unknown","message":"There is no such flight","arguments":{}}]}""")]
    [Arguments("controller", true, HttpStatusCode.BadRequest, """{"Name":[{"code":"Unknown","message":"There is no such flight","arguments":{}}]}""")]
    public async Task Should_List_What_A_Handler_Finds_The_Same_Way(string host, bool malformed, HttpStatusCode expected, string errors)
    {
        var (status, problem) = await Send($"api/{host}-flights/book", new { name = "Falcon", malformed });

        await status.Should().BeEqualTo(expected);
        await problem["errors"]!.ToJsonString().Should().BeEqualTo(errors);
    }

    [Test]
    public async Task Should_List_The_Failures_In_The_Extensions_Of_A_GraphQL_Error()
    {
        var (_, answer) = await Send("graphql", new { query = """mutation { planFlight(request: { name: "x", stages: [{ thrust: 0 }] }) { name } }""" });

        var extensions = answer["errors"]!.AsArray().Single()!["extensions"]!;
        await extensions["code"]!.GetValue<string>().Should().BeEqualTo("BAD_USER_INPUT");
        await extensions["errors"]!.ToJsonString().Should().BeEqualTo(JsonNode.Parse(Failures)!.ToJsonString());
    }

    private static async Task<(HttpStatusCode Status, JsonObject Answer)> Send(string address, object body)
    {
        await using var app = await InvalidRequestTests.Start();
        using var response = await app.GetTestClient().PostAsJsonAsync(new Uri(address, UriKind.Relative), body, Cancellation);
        return (response.StatusCode, ( await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) )!);
    }
}
