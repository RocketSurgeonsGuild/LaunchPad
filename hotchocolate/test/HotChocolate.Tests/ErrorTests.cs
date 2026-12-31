using System.Text.Json.Nodes;

using HotChocolate;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;

using ValidationResult = Rocket.Surgery.LaunchPad.Validation.ValidationResult;

namespace HotChocolate.Tests;

/// <summary>What a GraphQL server wired by its joints tells a client about a field that throws.</summary>
public class ErrorTests
{
    // What HotChocolate says of an exception it doesn't know.
    private const string Unexpected = "Unexpected Execution Error";

    [Test]
    [MatrixDataSource]
    public async Task Should_Say_What_An_Exception_Of_LaunchPad_Says(
        [Matrix("missing", "notSignedIn", "notAllowed", "failed", "ofTheApplication", "invalid")] string field,
        [Matrix(true, false)] bool details
    )
    {
        var (code, message) = field switch
        {
            "missing" => ("NOTFOUND", "nothing here"),
            "notSignedIn" => ("UNAUTHENTICATED", "who are you?"),
            "notAllowed" => ("FORBIDDEN", "not yours"),
            "failed" => ("FAILED", "bad request"),
            "ofTheApplication" => ("UNKNOWN", "the pad is taken"),
            "invalid" => ("BAD_USER_INPUT", "One or more validation errors occurred."),
            _ => throw new ArgumentOutOfRangeException(nameof(field)),
        };

        var error = await Error(field, details);

        await Message(error).Should().BeEqualTo(message);
        await Code(error).Should().BeEqualTo(code);
        if (field == "invalid") await error["extensions"]!["errors"]!.ToJsonString().Should().Contain("Name must not be empty");
    }

    [Test]
    public async Task Should_Leave_An_Unexpected_Exception_To_HotChocolate()
    {
        var error = await Error("unexpected", details: false);

        await Message(error).Should().BeEqualTo(Unexpected);
        await Code(error).Should().BeNull();
        await error.ToJsonString().Should().NotContain("Server=db1");
    }

    // The application asked for the details of its exceptions, which HotChocolate adds as extensions.
    [Test]
    public async Task Should_Give_The_Details_Of_An_Unexpected_Exception_When_The_Application_Asks_For_Them()
    {
        var error = await Error("unexpected", details: true);

        await Message(error).Should().BeEqualTo(Unexpected);
        await error["extensions"]!["exception"]!["message"]!.GetValue<string>().Should().BeEqualTo("Server=db1 did not answer");
        await error["extensions"]!["exception"]!["stackTrace"]!.GetValue<string>().Should().Contain(nameof(Query.Unexpected));
    }

    // An error the application reports itself says what the application wrote, whatever caused it.
    [Test]
    public async Task Should_Leave_An_Error_Of_The_Application_Alone()
    {
        var error = await Error("reported", details: false);

        await Message(error).Should().BeEqualTo("The database is away");
        await Code(error).Should().BeEqualTo("AWAY");
        await error.ToJsonString().Should().NotContain("Server=db1");
    }

    private static string? Message(JsonNode error) => error["message"]!.GetValue<string>();
    private static string? Code(JsonNode error) => error["extensions"]?["code"]?.GetValue<string>();

    private static async Task<JsonNode> Error(string field, bool details)
    {
        var cancellation = TestContext.Current!.Execution.CancellationToken;
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Services.AddGraphQLServer().AddQueryType<Query>().ModifyRequestOptions(options => options.IncludeExceptionDetails = details);
        await using var app = await builder.ConfigureDovetail(cancellation);
        app.MapGraphQL();
        await app.StartAsync(cancellation);
        using var client = app.GetTestClient();
        using var response = await client.PostAsJsonAsync("/graphql", new { query = $"{{ {field} }}" }, cancellation);
        var answer = JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellation))!;
        return await answer["errors"]!.AsArray().Should().HaveSingleItem() ?? throw new InvalidOperationException("The error is null");
    }

    public class Query
    {
        public string Missing() => throw new NotFoundException("nothing here");
        public string NotSignedIn() => throw new NotAuthenticatedException("who are you?");
        public string NotAllowed() => throw new NotAuthorizedException("not yours");
        public string Failed() => throw new RequestFailedException("bad request");
        public string OfTheApplication() => throw new PadTakenException();
        public string Invalid() => throw new ValidationFailedException(new ValidationResult([new("Name", "NotEmpty", "Name must not be empty")]));
        public string Unexpected() => throw new InvalidOperationException("Server=db1 did not answer");

        public string Reported() =>
            throw new GraphQLException(
                ErrorBuilder.New().SetMessage("The database is away").SetCode("AWAY").SetException(new InvalidOperationException("Server=db1 did not answer")).Build()
            );
    }

    // One of the application's own that says it is for the client, as LaunchPad's exceptions do.
    private sealed class PadTakenException() : ProblemDetailsException("the pad is taken");
}
