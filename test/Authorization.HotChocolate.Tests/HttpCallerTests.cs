namespace Authorization.HotChocolate.Tests;

/// <summary>The caller of a GraphQL request over HTTP, and what a refused one gets.</summary>
public class HttpCallerTests
{
    [Test]
    [Arguments(Application.Alice, "alice")]
    [Arguments(Application.Bob, "bob")]
    [Arguments(null, "Unauthorized")]
    public async Task Should_Have_The_User_Of_The_Request_In_A_Query(string? user, string expected)
    {
        await using var app = await Application.Start();
        var data = ( await app.Post(user, "{ whoAmI whoAmIInItsScope pads { whoAmI } }") )["data"]!;
        await data["whoAmI"]!.ToString().Should().BeEqualTo(expected);
        await data["whoAmIInItsScope"]!.ToString().Should().BeEqualTo(expected);
        await data["pads"]!.AsArray().Select(pad => pad!["whoAmI"]!.ToString()).Should().BeEquivalentTo([expected, expected]);
    }

    [Test]
    [Arguments(Application.Alice, "whoAmI", "alice")]
    [Arguments(Application.Alice, "launchRocket", "alice")]
    [Arguments(Application.Bob, "launchRocket", "FORBIDDEN")]
    [Arguments(null, "launchRocket", "UNAUTHENTICATED")]
    [Arguments(Application.Dana, "abortLaunch", "dana")]
    [Arguments(Application.Alice, "abortLaunch", "FORBIDDEN")]
    [Arguments(null, "abortLaunch", "UNAUTHENTICATED")]
    public async Task Should_Have_The_User_Of_The_Request_In_A_Mutation(string? user, string field, string expected)
    {
        await using var app = await Application.Start();
        var result = await app.Post(user, $"mutation {{ {field}(request: {{ rocket: \"Falcon\" }}) {{ by }} }}");
        await ( result["errors"] is { } ? result.Answer(field) : result["data"]![field]!["by"]!.ToString() ).Should().BeEqualTo(expected);
        if (result["errors"] is { } errors) await errors[0]!["extensions"]!["case"]!.ToString().Should().BeEqualTo(expected == "FORBIDDEN" ? "Forbidden" : "Unauthorized");
    }

    [Test]
    [Arguments("{ scrub }", "scrub")]
    [Arguments("mutation { scrubLaunch(request: { rocket: \"Falcon\" }) }", "scrubLaunch")]
    public async Task Should_Give_A_Refusal_That_Is_Thrown_The_Same_Codes(string query, string field)
    {
        await using var app = await Application.Start();
        await ( await app.Post(Application.Alice, query) ).Answer(field).Should().BeEqualTo("true");
        await ( await app.Post(Application.Bob, query) ).Answer(field).Should().BeEqualTo("FORBIDDEN");
        await ( await app.Post(null, query) ).Answer(field).Should().BeEqualTo("UNAUTHENTICATED");
    }

    /// <summary>The error names the field that was refused, and not the one beside it.</summary>
    [Test]
    public async Task Should_Check_Each_Field()
    {
        await using var app = await Application.Start();
        var result = await app.Post(Application.Bob, "mutation { whoAmI(request: { rocket: \"Falcon\" }) { by } launchRocket(request: { rocket: \"Falcon\" }) { by } }");
        await result["errors"]!.AsArray().Select(error => error!["path"]![0]!.ToString()).Should().BeEquivalentTo(["launchRocket"]);
    }
}
