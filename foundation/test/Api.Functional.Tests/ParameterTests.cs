extern alias keryxserver;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Functional.Keryx.Contracts;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.AspNetCore.Mvc.Joints;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Foundation.Joints;
using Rocket.Surgery.LaunchPad.OpenApi.Joints;
using Server = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     Route, query and header members of types that implement <c>IParsable&lt;T&gt;</c> explicitly (<c>bool</c>, <c>char</c> and one of the
///     application's own) on a running server: a value is parsed, and one that can't be answers 400 before the handler runs.
/// </summary>
public class ParameterTests
{
    private static readonly bool[] Servers = [false, true];

    private static readonly (string Path, string? Values)[] Requests =
    [
        ("route/true/A/2", "True A 2"),
        ("route/FALSE/%C3%A9/2", "False é 2"),
        ("route/yes/A/2", null),
        ("route/true/AB/2", null),
        ("route/true/A/second", null),
        ("required?crewed=true&pad=A&stage=2", "True A 2"),
        ("required?crewed=yes&pad=A&stage=2", null),
        ("required?crewed=true&pad=AB&stage=2", null),
        ("required?crewed=true&pad=A&stage=second", null),
        ("optional?crewed=false&pad=A&stage=2", "False A 2"),
        ("optional", "none none none"),
        ("optional?crewed=&pad=&stage=", "none none none"),
        ("optional?crewed=yes", null),
        ("optional?pad=AB", null),
        ("optional?stage=second", null),
        ("arrays?crewed=true&crewed=false&pad=A&pad=B&stage=1&stage=2&docked=true&docked=", "[True,False] [A,B] [1,2] [True,none]"),
        ("arrays?crewed=true&crewed=yes", null),
        ("arrays?pad=A&pad=BC", null),
        ("arrays?stage=1&stage=second", null),
        ("arrays?docked=true&docked=yes", null),
    ];

    public static IEnumerable<(bool Controllers, string Path, string? Values)> Cases() =>
        from request in Requests from controllers in Servers select (controllers, request.Path, request.Values);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Read_A_Value_Or_Answer_400(bool controllers, string path, string? values, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        using var response = await http.GetAsync(new Uri($"api/parameters/{path}", UriKind.Relative), cancellationToken);

        await Check(response, values, cancellationToken);
    }

    // What isn't nullable is required. MVC requires a string alone, and gives any other member of a controller the default of its type.
    [Test]
    [Arguments("pad=A&stage=2")]
    [Arguments("crewed=true&stage=2")]
    [Arguments("crewed=true&pad=A")]
    public async Task Should_Require_A_Value(string query, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers: false);
        using var http = server.GetTestClient();

        using var response = await http.GetAsync(new Uri($"api/parameters/required?{query}", UriKind.Relative), cancellationToken);

        await Check(response, null, cancellationToken);
    }

    private static readonly (string Crewed, string Pad, string? Stage, string? Values)[] HeaderRequests =
    [
        ("true", "A", "2", "True A 2"),
        ("true", "A", null, "True A none"),
        ("yes", "A", "2", null),
        ("true", "AB", "2", null),
        ("true", "A", "second", null),
    ];

    public static IEnumerable<(bool Controllers, string Crewed, string Pad, string? Stage, string? Values)> Headers() =>
        from request in HeaderRequests from controllers in Servers select (controllers, request.Crewed, request.Pad, request.Stage, request.Values);

    [Test]
    [MethodDataSource(nameof(Headers))]
    public async Task Should_Read_A_Header_Or_Answer_400(bool controllers, string crewed, string pad, string? stage, string? values, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("api/parameters/headers", UriKind.Relative));
        request.Headers.Add("X-Crewed", crewed);
        request.Headers.Add("X-Pad", pad);
        if (stage is { }) request.Headers.Add("X-Stage", stage);

        using var response = await http.SendAsync(request, cancellationToken);

        await Check(response, values, cancellationToken);
    }

    // Stage is in no JSON context: the document says what the endpoint takes for it, a string.
    [Test]
    [MatrixDataSource]
    public async Task Should_Describe_The_Parameters([Matrix(false, true)] bool controllers, [Matrix("v1", "internal")] string name, CancellationToken cancellationToken)
    {
        await using var server = await Start(controllers);
        using var http = server.GetTestClient();

        var document = await http.GetStringAsync(new Uri($"openapi/{name}.json", UriKind.Relative), cancellationToken);

        await OpenApiSchema.Errors(document).Should().BeEmpty();
        var paths = JsonElement.Parse(document).GetProperty("paths");
        await Types("route/{crewed}/{pad}/{stage}").Should().BeEqualTo("crewed: boolean, pad: string:char, stage: string");
        await Types("required").Should().BeEqualTo("crewed: boolean, pad: string:char, stage: string");
        await Types("optional").Should().BeEqualTo("crewed: boolean, pad: string:char, stage: string");
        await Types("headers").Should().BeEqualTo("X-Crewed: boolean, X-Pad: string:char, X-Stage: string");
        await Types("arrays").Should().BeEqualTo("crewed: [boolean], pad: [string:char], stage: [string], docked: [boolean?]");

        string Types(string route) =>
            string.Join(
                ", ",
                paths.GetProperty($"/api/parameters/{route}").GetProperty("get").GetProperty("parameters").EnumerateArray()
                     .Select(p => $"{p.GetProperty("name").GetString()}: {Type(p.GetProperty("schema"))}")
            );
    }

    // The v1 document is OpenAPI 3.0, which says nullable, and the other one 3.2, which has null among the types.
    private static string Type(JsonElement schema)
    {
        if (!schema.TryGetProperty("type", out var type)) return schema.GetRawText();
        var types = type.ValueKind == JsonValueKind.Array ? type.EnumerateArray().Select(t => t.GetString()!).ToArray() : [type.GetString()!];
        var isNullable = types.Contains("null") || schema.TryGetProperty("nullable", out _);
        var name = string.Join("|", types.Where(t => t != "null"));
        if (name == "array") name = $"[{Type(schema.GetProperty("items"))}]";
        return name + ( schema.TryGetProperty("format", out var format) ? $":{format.GetString()}" : "" ) + ( isNullable ? "?" : "" );
    }

    // With the joints that describe parameters in an application.
    private static async Task<WebApplication> Start(bool controllers)
    {
        var specular = ISpecularProvider.Mock();
        specular.GetAssemblies(Any(), Any(), Any(), Any()).Returns([]);
        var context = await DovetailContextBuilder.Create([], new Dictionary<object, object>(), []).Set(specular.Object).CreateAsync();
        return await Server.ServerApp.StartAsync(
            controllers,
            parameters: true,
            services: services =>
            {
                // The documents list the stream of the Rockets* hosts too.
                services.AddJsonTypeInfoResolver(StreamJsonContext.Default);
                IServiceJoint[] joints =
                    [new SystemTextJsonJoint(), new SystemJsonTextJoint(), .. controllers ? [new MvcSystemJsonTextJoint()] : Array.Empty<IServiceJoint>(), new OpenApiJoint()];
                foreach (var joint in joints) joint.Register(context, services);
            }
        );
    }

    private static async Task Check(HttpResponseMessage response, string? values, CancellationToken cancellationToken)
    {
        await response.StatusCode.Should().BeEqualTo(values is { } ? HttpStatusCode.OK : HttpStatusCode.BadRequest);
        if (values is null)
        {
            await response.Content.Headers.ContentType?.MediaType.Should().BeEqualTo("application/problem+json");
            return;
        }

        await ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("values").GetString().Should().BeEqualTo(values);
    }
}

[JsonSerializable(typeof(IAsyncEnumerable<RocketModel>))]
internal sealed partial class StreamJsonContext : JsonSerializerContext;
