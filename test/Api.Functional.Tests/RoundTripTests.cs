extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Kiota.Abstractions;
using StrawberryShake;
using Http = Api.Functional.Clients.Http;
using Proto = Rockets;

namespace Api.Functional.Tests;

/// <summary>
///     A server built by the generators, dispatching through Keryx, reached through the clients an application would generate from its specs:
///     Kiota (Chirograph's OpenApiClient) from the OpenAPI document, Grpc.Tools from the <c>.proto</c> (<c>RocketsService.GetProto()</c>) and
///     StrawberryShake from the GraphQL schema.
/// </summary>
public class RoundTripTests
{
    private static readonly Dictionary<string, (Func<bool, bool, bool, bool, Task<WebApplication>> Start, Func<string> Proto)> Servers = new()
    {
        ["Keryx"] = ((controllers, grpc, graphql, versioned) => keryxserver::Api.Functional.Keryx.Server.ServerApp.StartAsync(controllers, grpc, graphql, versioned), keryxserver::Api.Functional.Keryx.Server.RocketsService.GetProto),
    };

    [Test]
    [Arguments("Keryx", false)]
    [Arguments("Keryx", true)]
    public async Task Should_Round_Trip_Over_Http(string mediator, bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Servers[mediator].Start(controllers, false, false, false);
        var testServer = server.GetTestServer();
        // the registration Chirograph generates for the client (AddRocketsClient), sent to the test server
        var services = new ServiceCollection();
        // called through the alias: a using of the generated namespace looks unused to dotnet format, whose design-time build generates nothing
        Http.RocketsClientServiceCollectionExtensions
            .AddRocketsClient(services, options => options.BaseAddress = testServer.BaseAddress.ToString())
            .ConfigurePrimaryHttpMessageHandler(testServer.CreateHandler);
        await using var provider = services.BuildServiceProvider();
        var rockets = provider.GetRequiredService<Http.RocketsClient>().Api.Rockets;

        var id = ( await rockets.PostAsync(new() { Name = "Falcon" }, cancellationToken: cancellationToken) )!.Id!.Value;
        await Rocket(await rockets[id].GetAsync(cancellationToken: cancellationToken)).Should().BeEqualTo((id, "Falcon"));

        await Rocket(await rockets[id].PutAsync(new() { Name = "Falcon 9" }, cancellationToken: cancellationToken)).Should().BeEqualTo((id, "Falcon 9"));
        var other = ( await rockets.PostAsync(new() { Name = "Starship" }, cancellationToken: cancellationToken) )!.Id!.Value;
        // ListRockets streams application/x-ndjson, which Kiota hands over as the stream: one JSON rocket per line.
        await using var stream = await rockets.GetAsync(request => request.QueryParameters.Name = "Falcon 9", cancellationToken);
        using var reader = new StreamReader(stream!);
        var listed = ( await reader.ReadToEndAsync(cancellationToken) )
                    .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => Rocket(JsonSerializer.Deserialize<Http.Models.RocketModel>(line, JsonSerializerOptions.Web)));
        await listed.Should().BeEquivalentTo([(id, "Falcon 9")], CollectionOrdering.Matching);

        await rockets[id].DeleteAsync(cancellationToken: cancellationToken);
        await ( await ( (Func<Task>)( () => rockets[id].GetAsync(cancellationToken: cancellationToken) ) ).Should().Throw<ApiException>() ).ResponseStatusCode.Should().BeEqualTo(404);
        await Rocket(await rockets[other].GetAsync(cancellationToken: cancellationToken)).Should().BeEqualTo((other, "Starship"));
    }

    [Test]
    [Arguments("Keryx", false)]
    [Arguments("Keryx", true)]
    public async Task Should_Answer_Created_With_A_Location(string mediator, bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Servers[mediator].Start(controllers, false, false, false);
        using var http = server.GetTestClient();

        using var response = await http.PostAsync("api/rockets", new StringContent("""{"name":"Falcon"}""", Encoding.UTF8, "application/json"), cancellationToken);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);
        await ( await response.Headers.Location.Should().NotBeNull() )!.ToString().Should().StartWith("/api/rockets/");
        using var location = await http.GetAsync(response.Headers.Location, cancellationToken);
        await location.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    [Arguments("Keryx")]
    public async Task Should_Round_Trip_Over_Grpc(string mediator, CancellationToken cancellationToken)
    {
        await using var server = await Servers[mediator].Start(false, true, false, false);
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        var rockets = new Proto.Rockets.RocketsClient(channel);

        var id = ( await rockets.CreateRocketAsync(new() { Name = "Falcon" }, cancellationToken: cancellationToken) ).Id;
        await Rocket(await rockets.GetRocketAsync(new() { Id = id }, cancellationToken: cancellationToken)).Should().BeEqualTo((Guid.Parse(id), "Falcon"));
        await Rocket(await rockets.EditRocketAsync(new() { Id = id, Name = "Falcon 9" }, cancellationToken: cancellationToken)).Should().BeEqualTo((Guid.Parse(id), "Falcon 9"));
        using var list = rockets.ListRockets(new() { Name = "Falcon 9" }, cancellationToken: cancellationToken);
        await ( await list.ResponseStream.ReadAllAsync(cancellationToken).Select(Rocket).ToListAsync(cancellationToken) ).Should().BeEquivalentTo([(Guid.Parse(id), "Falcon 9")], CollectionOrdering.Matching);

        await rockets.DeleteRocketAsync(new() { Id = id }, cancellationToken: cancellationToken);
        await ( await ( (Func<Task>)( async () => await rockets.GetRocketAsync(new() { Id = id }, cancellationToken: cancellationToken) ) ).Should().Throw<RpcException>() ).StatusCode.Should().BeEqualTo(StatusCode.NotFound);
    }

    [Test]
    [Arguments("Keryx")]
    public async Task Should_Send_Mutations_Over_GraphQL(string mediator, CancellationToken cancellationToken)
    {
        await using var server = await Servers[mediator].Start(false, false, true, false);
        var services = new ServiceCollection();
        services.AddRocketsGraphQLClient()
                .ConfigureHttpClient(
                     client => client.BaseAddress = new(server.GetTestServer().BaseAddress, "graphql"),
                     builder => builder.ConfigurePrimaryHttpMessageHandler(() => server.GetTestServer().CreateHandler())
                 );
        await using var provider = services.BuildServiceProvider();
        // StrawberryShake's types are written into obj by a build target, so `dotnet format` (which loads the solution without building) can't
        // see them and removes a using of their namespace; qualified names don't depend on one.
        var rockets = provider.GetRequiredService<GraphQLClient.IRocketsGraphQLClient>();
        using var http = server.GetTestClient();

        var created = await rockets.CreateRocket.ExecuteAsync(new GraphQLClient.CreateRocketRequest { Name = "Falcon" }, cancellationToken);
        created.EnsureNoErrors();
        var id = created.Data!.CreateRocket.Id;
        var edited = await rockets.EditRocket.ExecuteAsync(new GraphQLClient.EditRocketRequest { Id = id, Name = "Falcon 9" }, cancellationToken);
        edited.EnsureNoErrors();
        await (edited.Data!.EditRocket.Id, edited.Data.EditRocket.Name).Should().BeEqualTo((id, "Falcon 9"));
        await ( await http.GetStringAsync($"api/rockets/{id}", cancellationToken) ).Should().Contain("Falcon 9");

        var deleted = await rockets.DeleteRocket.ExecuteAsync(new GraphQLClient.DeleteRocketRequest { Id = id }, cancellationToken);
        deleted.EnsureNoErrors();
        await ( await http.GetAsync($"api/rockets/{id}", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Map_Api_Versions_In_The_Path(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Servers["Keryx"].Start(controllers, false, false, true);
        using var http = server.GetTestClient();

        // CreateVersionedRocket is in the host's 1.0 and GetVersionedRocket in 2.0, each under its own version segment.
        using var created = await http.PostAsync("api/v1/versioned-rockets/rocket", new StringContent("""{"name":"Falcon"}""", Encoding.UTF8, "application/json"), cancellationToken);
        created.EnsureSuccessStatusCode();
        var id = JsonElement.Parse(await created.Content.ReadAsStringAsync(cancellationToken)).GetProperty("id").GetGuid();
        // The Location points at GetVersionedRocket, under its version.
        await created.Headers.Location!.ToString().Should().BeEqualTo($"/api/v2/versioned-rockets/{id}/rocket");
        await ( await http.GetStringAsync($"api/v2/versioned-rockets/{id}/rocket", cancellationToken) ).Should().Contain("Falcon");

        // GetVersionedRocket isn't in 1.0, and the query string names no version for a host whose versions are in the path.
        await ( await http.GetAsync($"api/v1/versioned-rockets/{id}/rocket", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        await ( await http.GetAsync($"api/versioned-rockets/{id}/rocket?api-version=2.0", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        await ( await http.GetAsync($"api/versioned-rockets/{id}/rocket", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);

        // The OpenAPI document describes the versioned paths.
        var paths = JsonElement.Parse(await http.GetStringAsync("openapi/v1.json", cancellationToken)).GetProperty("paths");
        await paths.TryGetProperty("/api/v1/versioned-rockets/rocket", out _).Should().BeTrue();
        await paths.TryGetProperty("/api/v2/versioned-rockets/{id}/rocket", out _).Should().BeTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Map_Api_Versions_In_The_Query_String(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Servers["Keryx"].Start(controllers, false, false, true);
        using var http = server.GetTestClient();

        // A host with VersionInQueryString is mapped with Asp.Versioning, which reads api-version.
        using var created = await http.PostAsync("api/query-versioned-rockets/rocket?api-version=1.0", new StringContent("""{"name":"Falcon"}""", Encoding.UTF8, "application/json"), cancellationToken);
        created.EnsureSuccessStatusCode();
        var id = JsonElement.Parse(await created.Content.ReadAsStringAsync(cancellationToken)).GetProperty("id").GetGuid();
        await ( await http.GetStringAsync($"api/query-versioned-rockets/{id}/rocket?api-version=2.0", cancellationToken) ).Should().Contain("Falcon");

        // GetQueryVersionedRocket isn't in 1.0, 3.0 isn't a version at all, and a request without a version names none: Asp.Versioning answers 400 to each.
        await ( await http.GetAsync($"api/query-versioned-rockets/{id}/rocket?api-version=1.0", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await ( await http.GetAsync($"api/query-versioned-rockets/{id}/rocket?api-version=3.0", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await ( await http.GetAsync($"api/query-versioned-rockets/{id}/rocket", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await ( await http.GetAsync($"api/v2/query-versioned-rockets/{id}/rocket", cancellationToken) ).StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    private static (Guid Id, string? Name) Rocket(Http.Models.RocketModel? rocket) => (rocket!.Id!.Value, rocket.Name);
    private static (Guid Id, string Name) Rocket(Proto.RocketModel rocket) => (Guid.Parse(rocket.Id), rocket.Name);
}
