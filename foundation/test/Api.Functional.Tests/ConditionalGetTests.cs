extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     A GET whose response has an <c>[ETag]</c> member answers 304, without its body, when <c>If-None-Match</c> matches the entity tag, and sends
///     <c>Cache-Control: private, no-cache</c> so the client keeps the response and asks again. The handler runs either way (ADR-0015).
///     <c>tagged</c> answers a union, <c>found</c> a nullable response; the entity tag of a rocket is its name.
/// </summary>
public class ConditionalGetTests
{
    private const string Revalidate = "private, no-cache";

    private static Task<WebApplication> Start(bool controllers, string? cacheControl = null) =>
        Launches.ServerApp.StartAsync(controllers, grpc: false, graphql: false, versioned: false, unions: true, cacheControl: cacheControl);

    public static IEnumerable<Func<(bool Controllers, string Route)>> Gets()
    {
        foreach (var controllers in new[] { false, true })
        {
            yield return () => (controllers, "tagged");
            yield return () => (controllers, "found");
        }
    }

    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Answer_Not_Modified_For_A_Matching_If_None_Match(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        using var response = await Get(http, rocket, route, "\"Falcon\"", cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotModified);
        await response.Headers.ETag?.Tag.Should().BeEqualTo("\"Falcon\"");
        await CacheControl(response).Should().BeEqualTo(Revalidate);
        await ( await response.Content.ReadAsByteArrayAsync(cancellationToken) ).Length.Should().BeEqualTo(0);
    }

    // The comparison is weak, so a W/ prefix is ignored; a list matches when any of its tags does, and * matches any current value.
    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Compare_Weakly_And_Match_A_List_Or_A_Wildcard(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        foreach (var header in new[] { "W/\"Falcon\"", "\"Heavy\", W/\"Falcon\"", "\"Heavy\",\"Falcon\"", "*" })
        {
            using var response = await Get(http, rocket, route, header, cancellationToken);
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotModified);
        }
    }

    // A tag that doesn't match answers the response as usual, with the header that lets the client revalidate it.
    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Answer_The_Response_And_Ask_The_Client_To_Revalidate_It(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        foreach (var header in new[] { null, "\"Heavy\"", "\"Heavy\", W/\"Starship\"" })
        {
            using var response = await Get(http, rocket, route, header, cancellationToken);
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
            await response.Headers.ETag?.Tag.Should().BeEqualTo("\"Falcon\"");
            await CacheControl(response).Should().BeEqualTo(Revalidate);
            await ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("name").GetString().Should().BeEqualTo("Falcon");
        }
    }

    // An application that sets Cache-Control itself keeps it, on the 200 and on the 304.
    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Keep_The_Cache_Control_The_Application_Sets(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers, "no-store");
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        using var ok = await Get(http, rocket, route, null, cancellationToken);
        await ok.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await CacheControl(ok).Should().BeEqualTo("no-store");

        using var notModified = await Get(http, rocket, route, "\"Falcon\"", cancellationToken);
        await notModified.StatusCode.Should().BeEqualTo(HttpStatusCode.NotModified);
        await CacheControl(notModified).Should().BeEqualTo("no-store");
    }

    // An error case, or a missing response, is never a 304, even for *.
    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Never_Answer_Not_Modified_For_An_Error(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Get(http, Guid.NewGuid(), route, "*", cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
        await CacheControl(response).Should().BeNull();
    }

    // A PUT whose response has an [ETag] member, and a GET whose response has none, answer as they did.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Leave_Other_Verbs_And_Responses_Without_An_Entity_Tag_Alone(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        var rocket = await Create(http, "Falcon", cancellationToken);

        using var rename = new HttpRequestMessage(HttpMethod.Put, $"api/launches/{rocket}/name") { Content = new StringContent("""{"name":"Heavy"}""", Encoding.UTF8, "application/json") };
        rename.Headers.TryAddWithoutValidation("If-None-Match", "\"Heavy\"");
        using var renamed = await http.SendAsync(rename, cancellationToken);
        await renamed.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await CacheControl(renamed).Should().BeNull();

        using var countdown = new HttpRequestMessage(HttpMethod.Get, $"api/launches/{rocket}/countdown");
        countdown.Headers.TryAddWithoutValidation("If-None-Match", "*");
        using var counted = await http.SendAsync(countdown, cancellationToken);
        await counted.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await CacheControl(counted).Should().BeNull();
    }

    // The OpenAPI document lists If-None-Match and the 304 of a conditional GET, and nothing of the kind for a PUT.
    [Test]
    [MethodDataSource(nameof(Gets))]
    public async Task Should_Describe_If_None_Match_And_Not_Modified_In_OpenApi(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var operation = document.GetProperty("paths").GetProperty($"/api/launches/{{id}}/{route}").GetProperty("get");

        var ifNoneMatch = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-None-Match");
        await ifNoneMatch.GetProperty("in").GetString().Should().BeEqualTo("header");
        await ifNoneMatch.GetProperty("schema").GetProperty("type").ToString().Should().Contain("string");
        var notModified = operation.GetProperty("responses").GetProperty("304");
        await notModified.TryGetProperty("content", out _).Should().BeFalse();
        await notModified.GetProperty("headers").TryGetProperty("ETag", out _).Should().BeTrue();
        await operation.GetProperty("responses").GetProperty("200").GetProperty("headers").TryGetProperty("Cache-Control", out _).Should().BeTrue();

        var put = document.GetProperty("paths").GetProperty("/api/launches/{id}/name").GetProperty("put");
        await put.GetProperty("responses").TryGetProperty("304", out _).Should().BeFalse();
        await put.GetProperty("parameters").EnumerateArray().Any(p => p.GetProperty("name").GetString() == "If-None-Match").Should().BeFalse();
    }

    // The header as the server wrote it: HttpClient's parsed value orders its directives its own way.
    private static string? CacheControl(HttpResponseMessage response) =>
        response.Headers.NonValidated.TryGetValues("Cache-Control", out var values) ? values.ToString() : null;

    private static async Task<Guid> Create(System.Net.Http.HttpClient http, string name, CancellationToken cancellationToken)
    {
        using var created = await http.PostAsync("api/rockets", new StringContent($$"""{"name":"{{name}}"}""", Encoding.UTF8, "application/json"), cancellationToken);
        created.EnsureSuccessStatusCode();
        return ( await created.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> Get(System.Net.Http.HttpClient http, Guid id, string route, string? ifNoneMatch, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/launches/{id}/{route}");
        if (ifNoneMatch is { }) request.Headers.TryAddWithoutValidation("If-None-Match", ifNoneMatch);
        return await http.SendAsync(request, cancellationToken);
    }
}
