using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore;

using Scalar.Tests.Contributor;

namespace Scalar.Tests;

/// <summary>
///     An application that references Rocket.Surgery.LaunchPad.Scalar serves the Scalar viewer and its OpenAPI documents with no code of its
///     own, in every environment, and the viewer offers every document the application has, with those another package adds.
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

    // Another package adds documents by registering them. They come after the OpenAPI documents although its joint ran first, so what the
    // viewer opens stays the same, and a document with the name of an OpenAPI document is an entry of its own.
    [Test]
    public async Task Should_List_The_Documents_Of_Another_Package_After_The_OpenApi_Documents()
    {
        await using var app = await Start("Production", contributor: true);
        using var client = app.GetTestClient();

        var viewer = await ScalarViewer.Open(client, cancellationToken: Cancellation);

        await viewer.Documents.Should().BeEquivalentTo(
            [
                new ScalarViewer.Document("internal", "openapi/internal.json"),
                new ScalarViewer.Document("public-v2", "openapi/public-v2.json"),
                new ScalarViewer.Document("v1", "openapi/v1.json"),
                new ScalarViewer.Document("internal events", "asyncapi/internal.json"),
                new ScalarViewer.Document("public-v2 events", "asyncapi/public-v2.json"),
            ],
            CollectionOrdering.Matching
        );
    }

    // As in an application whose operations are all generated: each is in the document of its audience, and none in the default one.
    [Test]
    public async Task Should_Not_Open_A_Document_Without_Endpoints()
    {
        await using var app = await Start("Production", contributor: true, document: "public-v2");
        using var client = app.GetTestClient();

        var viewer = await ScalarViewer.Open(client, cancellationToken: Cancellation);

        await viewer.Documents.Select(it => it.Title).Should().BeEquivalentTo(["public-v2", "internal", "v1", "internal events", "public-v2 events"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_List_A_Document_Served_By_Another_Site()
    {
        await using var app = await Start(
            "Production",
            configure: static services => services.AddSingleton(new ApiDocument("Partner", "https://partner.example/openapi.json"))
        );
        using var client = app.GetTestClient();

        var viewer = await ScalarViewer.Open(client, cancellationToken: Cancellation);

        await viewer.Documents[^1].Should().BeEqualTo(new ScalarViewer.Document("Partner", "https://partner.example/openapi.json"));
        await viewer.Resolve(new("http://localhost/scalar/"), viewer.Documents[^1]).Should().BeEqualTo(new Uri("https://partner.example/openapi.json"));
    }

    // The page works out the address of each document from its own, so the documents of another package are found where the OpenAPI ones are.
    [Test]
    [Arguments("")]
    [Arguments("/api/rockets")]
    public async Task Should_Fetch_Every_Document_Under_A_Path_Base(string pathBase)
    {
        await using var app = await Start("Production", contributor: true, pathBase: pathBase);
        using var client = app.GetTestClient();

        var viewer = await ScalarViewer.Open(client, pathBase, Cancellation);

        await viewer.Documents.Count.Should().BeEqualTo(5);
        foreach (var document in viewer.Documents)
        {
            var address = viewer.Resolve(new($"http://localhost{pathBase}/scalar/"), document);
            await address.AbsolutePath.Should().StartWith($"{pathBase}/");
            using var response = await client.GetAsync(address, Cancellation);
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        }
    }

    private static async Task<WebApplication> Start(
        string environment,
        bool mapOpenApi = false,
        bool contributor = false,
        string pathBase = "",
        string? document = null,
        Action<IServiceCollection>? configure = null
    )
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment, });
        builder.WebHost.UseTestServer();
        // The documents LaunchPadOpenApiDocumentsJoint registers for the audiences and versions of an application's operations.
        builder.Services.AddOpenApi("internal");
        builder.Services.AddOpenApi("public-v2");
        configure?.Invoke(builder.Services);
        var app = await builder.ConfigureDovetail(
            context =>
            {
                if (!contributor) context.ExceptJoint([typeof(EventDocumentsJoint),]);
            },
            Cancellation
        );
        // Routing comes after the path base is taken off the path, as it does in an application.
        if (pathBase.Length > 0) app.UsePathBase(pathBase).UseRouting();
        if (mapOpenApi) app.MapOpenApi();
        var rockets = app.MapGet("/rockets", () => TypedResults.Ok());
        if (document is { }) rockets.WithGroupName(document);
        await app.StartAsync(Cancellation);
        return app;
    }
}
