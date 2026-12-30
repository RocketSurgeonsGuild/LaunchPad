extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Api.Functional.Keryx.Contracts;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using ProtoBuf.Grpc.Client;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     Paged responses: <c>PageRockets</c> answers a <c>CursorPage&lt;RocketModel&gt;</c> and <c>NumberRockets</c> an <c>OffsetPage&lt;RocketModel&gt;</c>.
///     The HTTP servers send an RFC 8288 <c>Link</c> header that keeps the request's other query parameters; gRPC and GraphQL carry the page as
///     it is.
/// </summary>
public class PagingTests
{
    private static Task<WebApplication> Start(bool controllers = false, bool grpc = false, bool graphql = false) =>
        Launches.ServerApp.StartAsync(controllers, grpc, graphql, versioned: false, unions: true);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Link_The_Next_Cursor_Page_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        foreach (var name in new[] { "Falcon 3", "Delta", "Falcon 1", "Falcon 2" }) await Create(http, name, cancellationToken);

        using var first = await http.GetAsync("api/launches/paged?prefix=Falcon&limit=2&api-version=1.0", cancellationToken);
        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await Names(await first.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)).Should().BeEquivalentTo(["Falcon 1", "Falcon 2"], CollectionOrdering.Matching);
        var links = Links(first);
        await links.Keys.Should().BeEquivalentTo(["next"]);
        // The link keeps the other query parameters, the API version among them, and sets the cursor.
        await links["next"].Should().BeEqualTo("/api/launches/paged?prefix=Falcon&limit=2&api-version=1.0&after=2");

        using var last = await http.GetAsync(links["next"], cancellationToken);
        await Names(await last.Content.ReadFromJsonAsync<JsonElement>(cancellationToken)).Should().BeEquivalentTo(["Falcon 3"], CollectionOrdering.Matching);
        // The last page links nowhere.
        await last.Headers.Contains("Link").Should().BeFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Link_The_Pages_Around_An_Offset_Page_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        foreach (var name in new[] { "Falcon 1", "Falcon 2", "Falcon 3", "Falcon 4", "Falcon 5", "Delta" }) await Create(http, name, cancellationToken);

        using var middle = await http.GetAsync("api/launches/numbered?prefix=Falcon&page=2&pageSize=2", cancellationToken);
        await middle.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var body = await middle.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        await Names(body).Should().BeEquivalentTo(["Falcon 3", "Falcon 4"], CollectionOrdering.Matching);
        await body.GetProperty("totalCount").GetInt64().Should().BeEqualTo(5);
        var links = Links(middle);
        await links["first"].Should().BeEqualTo("/api/launches/numbered?prefix=Falcon&page=1&pageSize=2");
        await links["prev"].Should().BeEqualTo("/api/launches/numbered?prefix=Falcon&page=1&pageSize=2");
        await links["next"].Should().BeEqualTo("/api/launches/numbered?prefix=Falcon&page=3&pageSize=2");
        await links["last"].Should().BeEqualTo("/api/launches/numbered?prefix=Falcon&page=3&pageSize=2");

        // The first page has no prev, the last no next.
        using var first = await http.GetAsync("api/launches/numbered?prefix=Falcon&pageSize=2", cancellationToken);
        await Links(first).Keys.Should().BeEquivalentTo(["first", "next", "last"]);
        using var last = await http.GetAsync(links["last"], cancellationToken);
        await Links(last).Keys.Should().BeEquivalentTo(["first", "prev", "last"]);
    }

    // The OpenAPI document describes the page schema and the Link header of the 200.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_Pages_In_OpenApi(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        foreach (var path in new[] { "/api/launches/paged", "/api/launches/numbered" })
        {
            var ok = document.GetProperty("paths").GetProperty(path).GetProperty("get").GetProperty("responses").GetProperty("200");
            await ok.GetProperty("headers").EnumerateObject().Select(h => h.Name).Should().BeEquivalentTo(["Link"]);
            var reference = ok.GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()!;
            var schema = document.GetProperty("components").GetProperty("schemas").GetProperty(reference.Split('/')[^1]);
            await schema.GetProperty("properties").EnumerateObject().Select(p => p.Name).Should().Contain("items");
        }
    }

    [Test]
    public async Task Should_Carry_Pages_Over_Grpc(CancellationToken cancellationToken)
    {
        await using var server = await Start(grpc: true);
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        var rockets = channel.CreateGrpcService<Launches.IRocketsServiceContract>();
        var launches = channel.CreateGrpcService<Launches.ILaunchesServiceContract>();
        foreach (var name in new[] { "Falcon 1", "Falcon 2", "Falcon 3" }) await rockets.CreateRocket(new CreateRocket.Request(name));
        var options = new ProtoBuf.Grpc.CallContext(new CallOptions(cancellationToken: cancellationToken));

        var cursor = await launches.PageRockets(new PageRockets.Request("Falcon", null, 2), options);
        await cursor.Items.Select(r => r.Name).Should().BeEquivalentTo(["Falcon 1", "Falcon 2"], CollectionOrdering.Matching);
        await cursor.Next.Should().BeEqualTo("2");

        var offset = await launches.NumberRockets(new NumberRockets.Request("Falcon", 2, 2), options);
        await offset.Items.Select(r => r.Name).Should().BeEquivalentTo(["Falcon 3"], CollectionOrdering.Matching);
        await offset.TotalCount.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_Carry_Pages_Over_GraphQL(CancellationToken cancellationToken)
    {
        await using var server = await Start(graphql: true);
        using var http = server.GetTestClient();
        foreach (var name in new[] { "Falcon 1", "Falcon 2", "Falcon 3" }) await Create(http, name, cancellationToken);

        var body = JsonSerializer.Serialize(
            new
            {
                query = "mutation($request: PageRocketsRequest!) { pageRockets(request: $request) { items { name } next } }",
                variables = new { request = new { prefix = "Falcon", limit = 2 } },
            }
        );
        using var response = await http.PostAsync("graphql", new StringContent(body, Encoding.UTF8, "application/json"), cancellationToken);
        var page = ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("data").GetProperty("pageRockets");
        await Names(page).Should().BeEquivalentTo(["Falcon 1", "Falcon 2"], CollectionOrdering.Matching);
        await page.GetProperty("next").GetString().Should().BeEqualTo("2");
    }

    private static string[] Names(JsonElement page) => [.. page.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("name").GetString()!)];

    // The Link header's targets by relation: <uri>; rel="next", ...
    private static Dictionary<string, string> Links(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Link", out var values)
            ? values.SelectMany(v => v.Split(','))
                    .Select(link => link.Split(';', StringSplitOptions.TrimEntries))
                    .ToDictionary(parts => parts[1].Replace("rel=", "", StringComparison.Ordinal).Trim('"'), parts => parts[0].Trim('<', '>'))
            : [];

    private static async Task Create(System.Net.Http.HttpClient http, string name, CancellationToken cancellationToken)
    {
        using var created = await http.PostAsync("api/rockets", new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json"), cancellationToken);
        created.EnsureSuccessStatusCode();
    }
}
