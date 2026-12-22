using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Scalar.Tests;

/// <summary>
///     An application that references Rocket.Surgery.LaunchPad.Scalar serves the Scalar viewer and its OpenAPI documents with no code of its
///     own, in every environment, and the viewer offers every document the application has.
/// </summary>
public class ScalarJointTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments("Development")]
    [Arguments("Production")]
    public async Task Should_Serve_The_Viewer_In_Every_Environment(string environment)
    {
        await using var app = await Start(environment);
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(new Uri("/scalar/", UriKind.Relative), Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("text/html");
    }

    [Test]
    public async Task Should_Offer_Every_Document()
    {
        await using var app = await Start("Production");
        using var client = app.GetTestClient();

        var page = await client.GetStringAsync(new Uri("/scalar/", UriKind.Relative), Cancellation);

        await page.Should().Contain("openapi/v1.json");
        await page.Should().Contain("openapi/internal.json");
        await page.Should().Contain("openapi/public-v2.json");
    }

    // The first one is what the viewer opens, as none of them says it is the default.
    [Test]
    public async Task Should_List_The_OpenApi_Documents_In_The_Order_They_Were_Registered()
    {
        await using var app = await Start("Production");
        using var client = app.GetTestClient();

        var viewer = await ScalarViewer.Open(client, cancellationToken: Cancellation);

        await viewer.Documents.Should().BeEquivalentTo(
            [
                new ScalarViewer.Document("internal", "openapi/internal.json"),
                new ScalarViewer.Document("public-v2", "openapi/public-v2.json"),
                new ScalarViewer.Document("v1", "openapi/v1.json"),
            ],
            CollectionOrdering.Matching
        );
    }

    [Test]
    [Arguments("v1")]
    [Arguments("internal")]
    [Arguments("public-v2")]
    public async Task Should_Serve_Each_Document(string document)
    {
        await using var app = await Start("Production");
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(new Uri($"/openapi/{document}.json", UriKind.Relative), Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // An application that maps the documents itself, as it did before it had the viewer, still serves them.
    [Test]
    public async Task Should_Leave_The_Documents_An_Application_Maps_Itself()
    {
        await using var app = await Start("Production", mapOpenApi: true);
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(new Uri("/openapi/public-v2.json", UriKind.Relative), Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    private static async Task<WebApplication> Start(string environment, bool mapOpenApi = false)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment, });
        builder.WebHost.UseTestServer();
        // The documents LaunchPadOpenApiDocumentsJoint registers for the audiences and versions of an application's operations.
        builder.Services.AddOpenApi("internal");
        builder.Services.AddOpenApi("public-v2");
        var app = await builder.ConfigureDovetail(Cancellation);
        if (mapOpenApi) app.MapOpenApi();
        app.MapGet("/rockets", () => TypedResults.Ok());
        await app.StartAsync(Cancellation);
        return app;
    }
}
