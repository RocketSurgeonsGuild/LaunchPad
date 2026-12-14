extern alias keryxserver;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     <c>GetCountdown</c> is public and <c>StartCountdown</c> private on the Launches* HTTP hosts; every other operation has no audience, so is
///     internal. Each audience has its own OpenAPI document, which lists only its own operations; the versioned hosts are in the documents of
///     their versions.
/// </summary>
public class AudienceTests
{
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_Each_Operation_In_The_Document_Of_Its_Audience(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, unions: true);
        using var http = server.GetTestClient();

        var @public = await Operations(http, "public", cancellationToken);
        var @private = await Operations(http, "private", cancellationToken);
        var @internal = await Operations(http, "internal", cancellationToken);

        await @public.Should().BeEquivalentTo(["get /api/launches/{id}/countdown"]);
        await @private.Should().BeEquivalentTo(["post /api/launches/{id}/countdown"]);
        await @internal.Should().Contain("post /api/launches/{id}");
        await @internal.Should().Contain("get /api/rockets/{id}");
        await @internal.Should().NotContain("get /api/launches/{id}/countdown");
        await @internal.Should().NotContain("post /api/launches/{id}/countdown");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_A_Versioned_Operation_In_The_Document_Of_Its_Version(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(controllers, versioned: true);
        using var http = server.GetTestClient();

        var first = await Operations(http, "internal-v1", cancellationToken);
        var second = await Operations(http, "internal-v2", cancellationToken);

        // Whether the version is in the path or, with Asp.Versioning, in the query string.
        await first.Should().Contain("post /api/v1/versioned-rockets/rocket");
        await first.Should().Contain("post /api/query-versioned-rockets/rocket");
        await first.Should().NotContain("get /api/v2/versioned-rockets/{id}/rocket");
        await second.Should().Contain("get /api/v2/versioned-rockets/{id}/rocket");
        await second.Should().Contain("get /api/query-versioned-rockets/{id}/rocket");
        await second.Should().NotContain("post /api/v1/versioned-rockets/rocket");
    }

    [Test]
    public async Task Should_Serve_No_Document_For_An_Audience_Without_Operations(CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(unions: true);
        using var http = server.GetTestClient();

        var response = await http.GetAsync(new Uri("openapi/public-v3.json", UriKind.Relative), cancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    // An application that registers a document of the same name keeps its own: the joint adds nothing to it.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Leave_A_Document_The_Application_Registered_Itself(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Launches.ServerApp.StartAsync(
            controllers,
            unions: true,
            services: services => Launches.ServerApp.AddOwnOpenApiDocument(services, "public", "private")
        );
        using var http = server.GetTestClient();

        var @public = await Operations(http, "public", cancellationToken);

        await @public.Should().BeEquivalentTo(["post /api/launches/{id}/countdown"]);
    }

    private static async Task<string[]> Operations(System.Net.Http.HttpClient http, string document, CancellationToken cancellationToken)
    {
        var json = await http.GetFromJsonAsync<JsonElement>($"openapi/{document}.json", cancellationToken);
        return [.. json.GetProperty("paths").EnumerateObject().SelectMany(path => path.Value.EnumerateObject().Select(verb => $"{verb.Name} {path.Name}"))];
    }
}
