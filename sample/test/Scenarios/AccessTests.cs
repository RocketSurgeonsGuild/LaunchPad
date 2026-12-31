using System.Net;

using Sample.Testing;

namespace Sample.Scenarios;

/// <summary>No endpoint answers a caller who may not call it, except those listed here.</summary>
public class AccessTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Answer_Nobody_Who_Is_Not_Signed_In() => await Check(AlbaHost.Server.CreateClient(), HttpStatusCode.Unauthorized);

    [Test]
    public async Task Should_Answer_Nobody_Without_Scopes() => await Check(AlbaHost.CreateClient([]), HttpStatusCode.Forbidden);

    private async Task Check(HttpClient client, HttpStatusCode refusal)
    {
        var answers = await AlbaHost.CallAll(client, TestContext.CancellationToken);

        await string.Join('\n', answers.Where(z => z.Value != refusal).Select(static z => z.Key)).Should().BeEqualTo(Open);
        await answers.Count(z => z.Value == refusal).Should().BeGreaterThan(8);
    }

    private const string Open = """
        GET /health/
        GET /health/live
        GET /health/ready
        GET /openapi/{documentName}.json
        GET /scalar/favicon.svg
        GET /scalar/scalar.aspnetcore.js
        GET /scalar/scalar.js
        GET /scalar/{documentName?}
        """;
}
