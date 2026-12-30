extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Launches = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     Entity tag members of the types a handler keeps (a counter, a timestamp, a <c>Guid</c>, a row version, a strong ID): the HTTP servers
///     parse <c>If-Match</c> into the <c>[IfMatch]</c> member and send the <c>[ETag]</c> member as <c>ETag</c>, with the invariant culture and a
///     <c>byte[]</c> as base 64. Each operation answers with the entity tag it read.
/// </summary>
public class EntityTagTests
{
    private static Task<WebApplication> Start(bool controllers) => Launches.ServerApp.StartAsync(controllers, grpc: false, graphql: false, versioned: false, unions: true);

    public static IEnumerable<Func<(bool Controllers, string Route, string Tag)>> TypedTags()
    {
        foreach (var controllers in new[] { false, true })
        {
            yield return () => (controllers, "counted", "\"42\"");
            yield return () => (controllers, "stamped", "\"9000000000\"");
            yield return () => (controllers, "keyed", "\"3f2504e0-4f89-11d3-9a0c-0305e82c3301\"");
            yield return () => (controllers, "dated", "\"2026-12-14T10:30:00.0000000+01:00\"");
            yield return () => (controllers, "row", "\"AQIDBA==\"");
            yield return () => (controllers, "revision", "\"7c9e6679-7425-40de-944b-e07fc1f90ae7\"");
        }
    }

    [Test]
    [MethodDataSource(nameof(TypedTags))]
    public async Task Should_Read_If_Match_Into_A_Typed_Member_And_Send_It_As_The_ETag(bool controllers, string route, string tag, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var strong = await Echo(http, route, tag, cancellationToken);
        await strong.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await strong.Headers.ETag?.Tag.Should().BeEqualTo(tag);
        await ( await strong.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("version").ValueKind.Should().NotBeEqualTo(JsonValueKind.Null);

        // The weak prefix is dropped: the member gets the same value.
        using var weak = await Echo(http, route, "W/" + tag, cancellationToken);
        await weak.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await weak.Headers.ETag?.Tag.Should().BeEqualTo(tag);
    }

    public static IEnumerable<Func<(bool Controllers, string Route)>> Routes()
    {
        foreach (var controllers in new[] { false, true })
        {
            foreach (var route in new[] { "counted", "stamped", "keyed", "dated", "row", "revision" }) yield return () => (controllers, route);
        }
    }

    // * matches any current value, so the handler gets no entity tag and has nothing to compare.
    [Test]
    [MethodDataSource(nameof(Routes))]
    public async Task Should_Read_A_Wildcard_If_Match_As_No_Entity_Tag(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, "*", cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await response.Headers.ETag.Should().BeNull();
        await ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("version").ValueKind.Should().BeEqualTo(JsonValueKind.Null);
    }

    // A string member gets no entity tag for * either.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Read_A_Wildcard_If_Match_As_No_Entity_Tag_For_A_String(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        using var created = await http.PostAsync("api/rockets", new StringContent("""{"name":"Falcon"}""", Encoding.UTF8, "application/json"), cancellationToken);
        var id = ( await created.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("id").GetGuid();

        // RenameRocket answers 412 for any entity tag but the rocket's name, and renames whatever is there without one.
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/launches/{id}/name") { Content = new StringContent("""{"name":"Heavy"}""", Encoding.UTF8, "application/json") };
        request.Headers.TryAddWithoutValidation("If-Match", "*");
        using var response = await http.SendAsync(request, cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    // An If-Match that isn't a value of the member's type is a 400, and the handler doesn't run.
    [Test]
    [MethodDataSource(nameof(Routes))]
    public async Task Should_Answer_Bad_Request_For_An_If_Match_That_Does_Not_Parse(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, "\"not-a-version!\"", cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        await response.Headers.ETag.Should().BeNull();
    }

    // The headers are text whatever the member's type: the OpenAPI document describes both as strings.
    [Test]
    [MethodDataSource(nameof(Routes))]
    public async Task Should_Describe_Typed_Entity_Tags_As_Strings_In_OpenApi(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        var operation = document.GetProperty("paths").GetProperty($"/api/launches/tags/{route}").GetProperty("put");

        var ifMatch = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-Match");
        await ifMatch.GetProperty("in").GetString().Should().BeEqualTo("header");
        await ifMatch.GetProperty("schema").GetProperty("type").ToString().Should().Contain("string");
        await ifMatch.GetProperty("schema").TryGetProperty("format", out _).Should().BeFalse();
        var etag = operation.GetProperty("responses").GetProperty("200").GetProperty("headers").GetProperty("ETag");
        await etag.GetProperty("schema").GetProperty("type").ToString().Should().Contain("string");
    }

    public static IEnumerable<Func<(bool Controllers, string Route, string? IfMatch)>> MissingRequiredTags()
    {
        foreach (var controllers in new[] { false, true })
        {
            foreach (var route in new[] { "required/counted", "required/text", "required/edit" })
            {
                yield return () => (controllers, route, null);
                yield return () => (controllers, route, "*");
                // An empty header has no entity tag either.
                yield return () => (controllers, route, " ");
            }
        }
    }

    // A member that isn't nullable makes If-Match required: without an entity tag, or with *, which reads as none, the answer is 428 as
    // problem details, and the handler doesn't run.
    [Test]
    [MethodDataSource(nameof(MissingRequiredTags))]
    public async Task Should_Answer_Precondition_Required_Without_A_Required_If_Match(bool controllers, string route, string? ifMatch, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, ifMatch, cancellationToken);
        await response.StatusCode.Should().BeEqualTo((HttpStatusCode)428);
        await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
        await ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("status").GetInt32().Should().BeEqualTo(428);
        await response.Headers.ETag.Should().BeNull();
    }

    public static IEnumerable<Func<(bool Controllers, string Route, string Tag)>> RequiredTags()
    {
        foreach (var controllers in new[] { false, true })
        {
            yield return () => (controllers, "required/counted", "\"42\"");
            yield return () => (controllers, "required/text", "\"v7\"");
            yield return () => (controllers, "required/edit", "\"v7\"");
        }
    }

    // With the header, a required member gets its entity tag as an optional one does.
    [Test]
    [MethodDataSource(nameof(RequiredTags))]
    public async Task Should_Read_A_Required_If_Match(bool controllers, string route, string tag, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, tag, cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await response.Headers.ETag?.Tag.Should().BeEqualTo(tag);
    }

    // A nullable member keeps the header optional: without it the handler runs and gets no entity tag.
    [Test]
    [MethodDataSource(nameof(Routes))]
    public async Task Should_Leave_An_Optional_If_Match_Optional(bool controllers, string route, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, null, cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("version").ValueKind.Should().BeEqualTo(JsonValueKind.Null);
    }

    // The OpenAPI document marks a required If-Match required and lists the 428; an optional one is neither.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Describe_A_Required_If_Match_In_OpenApi(bool controllers, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/v1.json", cancellationToken);
        foreach (var route in new[] { "required/counted", "required/text" })
        {
            var operation = document.GetProperty("paths").GetProperty($"/api/launches/tags/{route}").GetProperty("delete");
            var ifMatch = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-Match");
            await ifMatch.TryGetProperty("required", out var required).Should().BeTrue();
            await required.GetBoolean().Should().BeTrue();
            await operation.GetProperty("responses").TryGetProperty("428", out _).Should().BeTrue();
        }

        var optional = document.GetProperty("paths").GetProperty("/api/launches/tags/counted").GetProperty("put");
        var optionalIfMatch = optional.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "If-Match");
        await ( optionalIfMatch.TryGetProperty("required", out var optionalRequired) && optionalRequired.GetBoolean() ).Should().BeFalse();
        await optional.GetProperty("responses").TryGetProperty("428", out _).Should().BeFalse();
    }

    public static IEnumerable<Func<(bool Controllers, string Route, string IfMatch, HttpStatusCode Status, string[] Versions)>> ListedTags()
    {
        foreach (var controllers in new[] { false, true })
        {
            yield return () => (controllers, "listed", "\"7\", W/\"8\",9", HttpStatusCode.OK, ["7", "8", "9"]);
            yield return () => (controllers, "listed", "\"7\"", HttpStatusCode.OK, ["7"]);
            yield return () => (controllers, "listed", "*", HttpStatusCode.OK, []);
            yield return () => (controllers, "required/listed", "\"AQI=\", \"Aw==\"", HttpStatusCode.OK, ["AQI=", "Aw=="]);
            yield return () => (controllers, "required/listed", "*", (HttpStatusCode)428, []);
            // One that doesn't parse refuses the header: the handler would see a part of it only.
            yield return () => (controllers, "listed", "\"7\", \"eight\"", HttpStatusCode.BadRequest, []);
            yield return () => (controllers, "required/listed", "\"AQI=\", \"not base 64\"", HttpStatusCode.BadRequest, []);
            yield return () => (controllers, "listed", "\"7\", \"8", HttpStatusCode.BadRequest, []);
            // So does a list where the request takes one entity tag, whether or not it parses.
            yield return () => (controllers, "counted", "\"7\", \"8\"", HttpStatusCode.BadRequest, []);
            yield return () => (controllers, "row", "\"AQI=\", \"Aw==\"", HttpStatusCode.BadRequest, []);
            yield return () => (controllers, "required/text", "\"v7\", \"v8\"", HttpStatusCode.BadRequest, []);
        }
    }

    [Test]
    [MethodDataSource(nameof(ListedTags))]
    public async Task Should_Read_Every_Entity_Tag_Or_Refuse_The_Header(bool controllers, string route, string ifMatch, HttpStatusCode status, string[] versions, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await Echo(http, route, ifMatch, cancellationToken);

        await response.StatusCode.Should().BeEqualTo(status);
        if (status != HttpStatusCode.OK)
        {
            await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
            return;
        }

        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        await answer.GetProperty("versions").EnumerateArray().Select(z => z.GetString()!).Should().BeEquivalentTo(versions, CollectionOrdering.Matching);
    }

    private static async Task<HttpResponseMessage> Echo(System.Net.Http.HttpClient http, string route, string? ifMatch, CancellationToken cancellationToken)
    {
        // The required entity tags are DELETE operations, without a body, except required/edit, a PUT whose body has a required string, and
        // required/listed, one whose required list has to stay out of what MVC asks of the body.
        using var request = route.StartsWith("required/", StringComparison.Ordinal) && route is not ( "required/edit" or "required/listed" )
            ? new HttpRequestMessage(HttpMethod.Delete, $"api/launches/tags/{route}")
            : new HttpRequestMessage(HttpMethod.Put, $"api/launches/tags/{route}")
            {
                Content = new StringContent(route == "required/edit" ? "{\"name\":\"Falcon\"}" : "{}", Encoding.UTF8, "application/json"),
            };
        if (ifMatch is { }) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await http.SendAsync(request, cancellationToken);
    }
}
