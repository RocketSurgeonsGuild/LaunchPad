using System.Net;

using Sample.Testing;

namespace Sample.Pages.Tests;

/// <summary>Who may open the pages, and where a visitor who may not is sent.</summary>
public class AccessTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Show_Nobody_A_Rocket_Who_Is_Not_Signed_In()
    {
        var answers = await AlbaHost.CallAll(AlbaHost.Server.CreateClient(), TestContext.CancellationToken);

        await Pages(answers, HttpStatusCode.Redirect).Should().BeEqualTo("""
            GET /Rockets
            GET /Rockets/Create
            GET /Rockets/Delete/{id:guid}
            GET /Rockets/Edit/{id:guid}
            GET /Rockets/Index
            GET /Rockets/View/{id:guid}
            """);
        // whatever else there is, anyone may open
        var open = answers.Where(static z => z.Value is not HttpStatusCode.Redirect).Select(static z => $"{z.Key} {(int)z.Value}");
        await string.Join('\n', open).Should().BeEqualTo("""
            GET / 200
            GET /Error 200
            GET /Index 200
            GET /Privacy 200
            GET /health/ 200
            GET /health/live 200
            GET /health/ready 200
            GET /openapi/{documentName}.json 404
            GET /scalar/favicon.svg 200
            GET /scalar/scalar.aspnetcore.js 200
            GET /scalar/scalar.js 200
            GET /scalar/{documentName?} 200
            GET /sign-in 200
            """);
    }

    [Test]
    public async Task Should_Show_Nobody_A_Rocket_Without_Scopes()
    {
        var answers = await AlbaHost.CallAll(AlbaHost.CreateClient([]), TestContext.CancellationToken);

        // the page with the empty form sends no request before it is submitted
        await Pages(answers, HttpStatusCode.Redirect).Should().BeEqualTo("""
            GET /Rockets
            GET /Rockets/Delete/{id:guid}
            GET /Rockets/Edit/{id:guid}
            GET /Rockets/Index
            GET /Rockets/View/{id:guid}
            """);
    }

    private static string Pages(IReadOnlyDictionary<string, HttpStatusCode> answers, HttpStatusCode status) =>
        string.Join('\n', answers.Where(z => z.Value == status).Select(static z => z.Key));
}
