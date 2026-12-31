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
///     A handler that returns a union (<c>LaunchRocketResult</c>: the rocket, <c>RocketNotFound</c> or <c>NotReady</c>) on every transport: the value
///     case answers as a plain response, each error case in the transport's own error shape, named by its case.
/// </summary>
public class UnionTests
{
    private static Task<WebApplication> Start(bool controllers = false, bool grpc = false, bool graphql = false) =>
        Launches.ServerApp.StartAsync(controllers, grpc, graphql, versioned: false, unions: true);

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Answer_Union_Cases_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var falcon = await Create(http, "Falcon", cancellationToken);
        var grounded = await Create(http, "Grounded", cancellationToken);
        var unknown = Guid.NewGuid();

        using var launched = await http.PostAsync($"api/launches/{falcon}", EmptyBody(), cancellationToken);
        await launched.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await launched.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("name").GetString().Should().BeEqualTo("Falcon");

        var notFound = await Problem(http, $"api/launches/{unknown}", HttpStatusCode.NotFound, cancellationToken);
        await notFound.GetProperty("case").GetString().Should().BeEqualTo("RocketNotFound");
        await notFound.GetProperty("status").GetInt32().Should().BeEqualTo(404);
        await notFound.GetProperty("id").GetGuid().Should().BeEqualTo(unknown);

        var notReady = await Problem(http, $"api/launches/{grounded}", HttpStatusCode.UnprocessableEntity, cancellationToken);
        await notReady.GetProperty("case").GetString().Should().BeEqualTo("NotReady");
        await notReady.GetProperty("reason").GetString().Should().BeEqualTo("grounded");
    }

    // [ApiError(410)] and no more: the other transports' answers follow from the HTTP status.
    [Test]
    public async Task Should_Answer_A_Case_With_Only_An_Http_Status_Over_Every_Transport(CancellationToken cancellationToken)
    {
        var unknown = Guid.NewGuid();
        foreach (var controllers in new[] { false, true })
        {
            await using var server = await Start(controllers);
            using var http = server.GetTestClient();
            var problem = await Problem(http, $"api/launches/{unknown}/recover", HttpStatusCode.Gone, cancellationToken);
            await problem.GetProperty("case").GetString().Should().BeEqualTo("Scrapped");
            await problem.GetProperty("id").GetGuid().Should().BeEqualTo(unknown);
        }

        await using (var server = await Start(grpc: true))
        {
            using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
            var launches = channel.CreateGrpcService<Launches.ILaunchesServiceContract>();
            var error = await ( (Func<Task>)( async () => await launches.RecoverRocket(new RecoverRocket.Request(unknown), new(new CallOptions(cancellationToken: cancellationToken))) ) ).Should().Throw<RpcException>();
            await error.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
            await error.Trailers.GetValue("case").Should().BeEqualTo("Scrapped");
        }

        await using (var server = await Start(graphql: true))
        {
            using var http = server.GetTestClient();
            var body = JsonSerializer.Serialize(new { query = "mutation($request: RecoverRocketRequest!) { recoverRocket(request: $request) { id } }", variables = new { request = new { id = unknown } } });
            using var response = await http.PostAsync("graphql", new StringContent(body, Encoding.UTF8, "application/json"), cancellationToken);
            var error = ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("errors")[0].GetProperty("extensions");
            await error.GetProperty("code").GetString().Should().BeEqualTo("NOT_FOUND");
            await error.GetProperty("case").GetString().Should().BeEqualTo("Scrapped");
        }
    }

    // A stream of unions streams its value cases and ends with the first error case: as the response's problem before anything was written,
    // as the last line after.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_End_A_Stream_Of_Unions_With_Its_Error_Case_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var falcon = await Create(http, "Falcon", cancellationToken);
        await Create(http, "Grounded", cancellationToken);

        using var values = await http.GetAsync("api/launches?name=Falcon", cancellationToken);
        await values.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await Lines(await values.Content.ReadAsStringAsync(cancellationToken)).Select(l => l.GetProperty("id").GetGuid()).Should().BeEquivalentTo([falcon], CollectionOrdering.Matching);

        using var first = await http.GetAsync("api/launches?name=Grounded", cancellationToken);
        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await first.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        await ( await first.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("case").GetString().Should().BeEqualTo("NotReady");

        using var later = await http.GetAsync("api/launches", cancellationToken);
        await later.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var lines = Lines(await later.Content.ReadAsStringAsync(cancellationToken));
        await lines.Length.Should().BeEqualTo(2);
        await lines[0].GetProperty("name").GetString().Should().BeEqualTo("Falcon");
        await lines[1].GetProperty("case").GetString().Should().BeEqualTo("NotReady");
        await lines[1].GetProperty("status").GetInt32().Should().BeEqualTo(422);
        await lines[1].GetProperty("reason").GetString().Should().BeEqualTo("grounded");
    }

    // Optimistic concurrency: the response's [ETag] member is the ETag header, If-Match is read into the request's [IfMatch] member without
    // its quotes or weak prefix, and a tag that is no longer current answers 412 with the case's name.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Send_An_Entity_Tag_And_Answer_Precondition_Failed_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        using var renamed = await Rename(http, rocket, "Heavy", "\"Falcon\"", cancellationToken);
        await renamed.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await renamed.Headers.ETag?.Tag.Should().BeEqualTo("\"Heavy\"");
        await ( await renamed.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("version").GetString().Should().BeEqualTo("Heavy");

        using var stale = await Rename(http, rocket, "Starship", "\"Falcon\"", cancellationToken);
        await stale.StatusCode.Should().BeEqualTo(HttpStatusCode.PreconditionFailed);
        await stale.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        await stale.Headers.ETag.Should().BeNull();
        var problem = await stale.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        await problem.GetProperty("case").GetString().Should().BeEqualTo("RocketPreconditionFailed");
        await problem.GetProperty("status").GetInt32().Should().BeEqualTo(412);

        using var weak = await Rename(http, rocket, "Starship", "W/\"Heavy\"", cancellationToken);
        await weak.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await weak.Headers.ETag?.Tag.Should().BeEqualTo("\"Starship\"");

        using var unconditional = await Rename(http, rocket, "Falcon", null, cancellationToken);
        await unconditional.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // A patch operation carries its If-Match to the request it patches, so RenameRocket's handler checks it for PATCH as it does for PUT.
    // The patch's GetRequest loads the current entity tag into the full request: a PATCH without If-Match replaces it with null, and renames.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Answer_Precondition_Failed_To_A_Stale_Patch_Over_Http(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        using var patched = await PatchName(http, rocket, "Heavy", "\"Falcon\"", cancellationToken);
        await patched.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await patched.Headers.ETag?.Tag.Should().BeEqualTo("\"Heavy\"");

        using var stale = await PatchName(http, rocket, "Starship", "\"Falcon\"", cancellationToken);
        await stale.StatusCode.Should().BeEqualTo(HttpStatusCode.PreconditionFailed);
        var problem = await stale.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        await problem.GetProperty("case").GetString().Should().BeEqualTo("RocketPreconditionFailed");
        await problem.GetProperty("status").GetInt32().Should().BeEqualTo(412);

        using var unconditional = await PatchName(http, rocket, "Starship", null, cancellationToken);
        await unconditional.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await unconditional.Headers.ETag?.Tag.Should().BeEqualTo("\"Starship\"");
    }

    // A write goes ahead when any entity tag the caller sent is the current one, wherever it is in the list and however weak.
    [Test]
    [Arguments(false, "PUT")]
    [Arguments(false, "PATCH")]
    [Arguments(true, "PUT")]
    [Arguments(true, "PATCH")]
    public async Task Should_Compare_Every_Entity_Tag_Of_If_Match(bool controllers, string verb, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        await ( await Status("Heavy", "\"Atlas\", \"Falcon\"") ).Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Status("Starship", "\"Atlas\",\"Vega\",W/\"Heavy\"") ).Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Status("Falcon", "\"Atlas\"", "\"Starship\", \"Vega\"") ).Should().BeEqualTo(HttpStatusCode.OK);

        await ( await Status("Vega", "\"Atlas\", \"Heavy\"") ).Should().BeEqualTo(HttpStatusCode.PreconditionFailed);
        await ( await Status("Vega", "\"Atlas\"", "\"Heavy\"") ).Should().BeEqualTo(HttpStatusCode.PreconditionFailed);
        await ( await Status("Vega", "\"Falcon\", *") ).Should().BeEqualTo(HttpStatusCode.BadRequest);
        await ( await Status("Vega", "*") ).Should().BeEqualTo(HttpStatusCode.OK);

        async Task<HttpStatusCode> Status(string name, params string[] ifMatch)
        {
            using var request = new HttpRequestMessage(new(verb), $"api/launches/{rocket}/name") { Content = new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json") };
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
            using var response = await http.SendAsync(request, cancellationToken);
            return response.StatusCode;
        }
    }

    // The OpenAPI document describes the If-Match header, the ETag header of the answer and the 412.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_Entity_Tags_In_OpenApi(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var operation = document.GetProperty("paths").GetProperty("/api/launches/{id}/name").GetProperty("put");

        await operation.GetProperty("parameters").EnumerateArray().Where(p => p.GetProperty("in").GetString() == "header").Select(p => p.GetProperty("name").GetString()).Should().BeEquivalentTo(["If-Match"]);
        var ifMatch = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-Match");
        await ifMatch.GetProperty("schema").GetProperty("type").ToString().Should().Contain("string");
        await ifMatch.GetProperty("description").GetString().Should().Contain("separated by commas");
        await operation.GetProperty("responses").EnumerateObject().Select(r => r.Name).Should().BeEquivalentTo(["200", "400", "404", "412"]);
        await operation.GetProperty("responses").GetProperty("200").GetProperty("headers").EnumerateObject().Select(h => h.Name).Should().BeEquivalentTo(["ETag"]);
    }

    // The .proto declares the error cases' messages, so a client generated from it can decode the case-bin trailer.
    [Test]
    public async Task Should_Declare_Error_Cases_In_The_Proto()
    {
        var proto = Launches.LaunchesService.GetProto();

        await proto.Should().Contain("message RocketNotFound");
        await proto.Should().Contain("message NotReady");
        await Task.CompletedTask;
    }

    // The OpenAPI document describes each error case's status as a ProblemDetails response, so clients generated from it see them.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_Union_Cases_In_OpenApi(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var responses = document.GetProperty("paths").GetProperty("/api/launches/{id}").GetProperty("post").GetProperty("responses");

        await responses.EnumerateObject().Select(r => r.Name).Should().BeEquivalentTo(["200", "400", "404", "422"]);
        await responses.GetProperty("422").GetProperty("content").EnumerateObject().Select(c => c.Name).Should().Contain("application/problem+json");
    }

    [Test]
    public async Task Should_Answer_Union_Cases_Over_Grpc(CancellationToken cancellationToken)
    {
        await using var server = await Start(grpc: true);
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        // The code-first contracts the server generated, so the test needs no .proto of its own.
        var rockets = channel.CreateGrpcService<Launches.IRocketsServiceContract>();
        var launches = channel.CreateGrpcService<Launches.ILaunchesServiceContract>();
        var falcon = ( await rockets.CreateRocket(new CreateRocket.Request("Falcon")) ).Id;
        var grounded = ( await rockets.CreateRocket(new CreateRocket.Request("Grounded")) ).Id;
        var unknown = Guid.NewGuid();

        await ( await launches.LaunchRocket(new LaunchRocket.Request(falcon), new(new CallOptions(cancellationToken: cancellationToken))) ).Name.Should().BeEqualTo("Falcon");

        var notFound = await ( (Func<Task>)( async () => await launches.LaunchRocket(new LaunchRocket.Request(unknown), new(new CallOptions(cancellationToken: cancellationToken))) ) ).Should().Throw<RpcException>();
        await notFound.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
        await notFound.Trailers.GetValue("case").Should().BeEqualTo("RocketNotFound");
        await ProtoBuf.Serializer.Deserialize<RocketNotFound>(notFound.Trailers.GetValueBytes("case-bin")).Id.Should().BeEqualTo(unknown);

        var notReady = await ( (Func<Task>)( async () => await launches.LaunchRocket(new LaunchRocket.Request(grounded), new(new CallOptions(cancellationToken: cancellationToken))) ) ).Should().Throw<RpcException>();
        await notReady.StatusCode.Should().BeEqualTo(StatusCode.FailedPrecondition);
        await notReady.Trailers.GetValue("case").Should().BeEqualTo("NotReady");
        await ProtoBuf.Serializer.Deserialize<NotReady>(notReady.Trailers.GetValueBytes("case-bin")).Reason.Should().BeEqualTo("grounded");
    }

    [Test]
    public async Task Should_Answer_Union_Cases_Over_GraphQL(CancellationToken cancellationToken)
    {
        await using var server = await Start(graphql: true);
        using var http = server.GetTestClient();
        var falcon = await Create(http, "Falcon", cancellationToken);
        var grounded = await Create(http, "Grounded", cancellationToken);
        var unknown = Guid.NewGuid();

        await ( await Launch(http, falcon, cancellationToken) ).GetProperty("data").GetProperty("launchRocket").GetProperty("name").GetString().Should().BeEqualTo("Falcon");

        var notFound = ( await Launch(http, unknown, cancellationToken) ).GetProperty("errors")[0].GetProperty("extensions");
        await notFound.GetProperty("code").GetString().Should().BeEqualTo("NOT_FOUND");
        await notFound.GetProperty("case").GetString().Should().BeEqualTo("RocketNotFound");
        await notFound.GetProperty("id").GetGuid().Should().BeEqualTo(unknown);

        var notReady = ( await Launch(http, grounded, cancellationToken) ).GetProperty("errors")[0].GetProperty("extensions");
        await notReady.GetProperty("code").GetString().Should().BeEqualTo("UNPROCESSABLE");
        await notReady.GetProperty("case").GetString().Should().BeEqualTo("NotReady");
        await notReady.GetProperty("reason").GetString().Should().BeEqualTo("grounded");
    }

    /// <summary>A mutation tells a field the client left out from one it sent, so a patch changes only what is sent.</summary>
    [Test]
    public async Task Should_Change_Only_The_Fields_A_Patch_Has_Over_GraphQL(CancellationToken cancellationToken)
    {
        await using var server = await Start(graphql: true);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        await ( await Patch("") ).GetProperty("data").GetProperty("patchRocketName").GetProperty("name").GetString().Should().BeEqualTo("Falcon");
        await ( await Patch("name: \"Heavy\", ifMatch: \"Falcon\"") ).GetProperty("data").GetProperty("patchRocketName").GetProperty("name").GetString().Should().BeEqualTo("Heavy");
        await ( await Patch("name: \"Starship\", ifMatch: \"Falcon\"") ).GetProperty("errors")[0].GetProperty("extensions").GetProperty("case").GetString().Should().BeEqualTo("RocketPreconditionFailed");
        await ( await Patch("") ).GetProperty("data").GetProperty("patchRocketName").GetProperty("name").GetString().Should().BeEqualTo("Heavy");

        async Task<JsonElement> Patch(string fields)
        {
            var query = $$"""mutation { patchRocketName(request: { id: "{{rocket}}" {{fields}} }) { name } }""";
            using var response = await http.PostAsJsonAsync("graphql", new { query }, cancellationToken);
            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }
    }

    /// <summary>A null a client sends isn't taken for a field it left out: the rules of the whole request reject it.</summary>
    [Test]
    [Arguments("", "Falcon", "FIRST")]
    [Arguments("stage: SECOND", "Falcon", "SECOND")]
    [Arguments("name: \"Heavy\"", "Heavy", "FIRST")]
    [Arguments("name: null", null, null)]
    public async Task Should_Patch_Each_Kind_Of_Member_Over_GraphQL(string fields, string? name, string? stage, CancellationToken cancellationToken)
    {
        await using var server = await Start(graphql: true);
        using var http = server.GetTestClient();
        var query = $$"""mutation { patchRocketStage(request: { id: "{{Guid.NewGuid()}}" {{fields}} }) { name stage } }""";

        using var response = await http.PostAsJsonAsync("graphql", new { query }, cancellationToken);
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

        if (name is null)
        {
            var error = answer.GetProperty("errors")[0].GetProperty("extensions");
            await error.GetProperty("code").GetString().Should().BeEqualTo("BAD_USER_INPUT");
            await error.GetProperty("errors").GetProperty("Name")[0].GetProperty("code").GetString().Should().BeEqualTo("NotEmpty");
            return;
        }

        var rocket = answer.GetProperty("data").GetProperty("patchRocketStage");
        await (rocket.GetProperty("name").GetString(), rocket.GetProperty("stage").GetString()).Should().BeEqualTo((name, stage));
    }

    [Test]
    public async Task Should_End_A_Stream_Of_Unions_With_Its_Error_Case_Over_Grpc(CancellationToken cancellationToken)
    {
        await using var server = await Start(grpc: true);
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        var rockets = channel.CreateGrpcService<Launches.IRocketsServiceContract>();
        var launches = channel.CreateGrpcService<Launches.ILaunchesServiceContract>();
        var falcon = ( await rockets.CreateRocket(new CreateRocket.Request("Falcon")) ).Id;
        await rockets.CreateRocket(new CreateRocket.Request("Grounded"));

        var received = new List<Guid>();
        var error = await ( (Func<Task>)( async () =>
            {
                await foreach (var rocket in launches.ListLaunches(new ListLaunches.Request(null), new(new CallOptions(cancellationToken: cancellationToken)))) received.Add(rocket.Id);
            } ) ).Should().Throw<RpcException>();

        await received.Should().BeEquivalentTo([falcon], CollectionOrdering.Matching);
        await error.StatusCode.Should().BeEqualTo(StatusCode.FailedPrecondition);
        await error.Trailers.GetValue("case").Should().BeEqualTo("NotReady");
    }

    private static JsonElement[] Lines(string ndjson) =>
        [.. ndjson.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonElement.Parse(line))];

    private static async Task<Guid> Create(System.Net.Http.HttpClient http, string name, CancellationToken cancellationToken)
    {
        using var created = await http.PostAsync("api/rockets", new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json"), cancellationToken);
        created.EnsureSuccessStatusCode();
        return ( await created.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> Problem(System.Net.Http.HttpClient http, string uri, HttpStatusCode status, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsync(uri, EmptyBody(), cancellationToken);
        await response.StatusCode.Should().BeEqualTo(status);
        await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
    }

    private static async Task<HttpResponseMessage> Rename(System.Net.Http.HttpClient http, Guid id, string name, string? ifMatch, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/launches/{id}/name") { Content = new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json") };
        if (ifMatch is { }) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await http.SendAsync(request, cancellationToken);
    }

    private static async Task<HttpResponseMessage> PatchName(System.Net.Http.HttpClient http, Guid id, string name, string? ifMatch, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, $"api/launches/{id}/name") { Content = new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json") };
        if (ifMatch is { }) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await http.SendAsync(request, cancellationToken);
    }

    // LaunchRocket is a POST: its body is the request, and the route's id is applied on top.
    private static StringContent EmptyBody() => new("{}", Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Launch(System.Net.Http.HttpClient http, Guid id, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Serialize(
            new
            {
                query = "mutation($request: LaunchRocketRequest!) { launchRocket(request: $request) { id name } }",
                variables = new { request = new { id } },
            }
        );
        using var response = await http.PostAsync("graphql", new StringContent(body, Encoding.UTF8, "application/json"), cancellationToken);
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
    }
}
