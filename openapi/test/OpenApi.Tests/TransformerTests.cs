using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Joinery.Dovetail;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;

using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.OpenApi.Joints;

namespace OpenApi.Tests;

/// <summary>What <see cref="OpenApiJoint" /> adds to the description of a hand-written endpoint.</summary>
public class TransformerTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments(StatusCodes.Status201Created, "Location")]
    [Arguments(StatusCodes.Status401Unauthorized, "WWW-Authenticate")]
    public async Task Should_Describe_The_Header_Of_A_Response(int status, string header)
    {
        await using var app = await Start(static app => app.MapPost("/rockets", () => TypedResults.Ok()).Produces(201).Produces(401).Produces(403).Produces(404));
        var responses = ( await Document(app) )["paths"]!["/rockets"]!["post"]!["responses"]!;

        await responses[$"{status}"]!["headers"]!.AsObject().Select(static z => z.Key).Should().BeEquivalentTo([header]);
        await responses[$"{status}"]!["headers"]![header]!["schema"]!["type"]!.ToString().Should().BeEqualTo("string");
        await responses["200"]!["headers"].Should().BeNull();
        // No rule of the endpoint names a scope that the header could ask for.
        await responses["403"]!["headers"].Should().BeNull();
        await responses["404"]!["headers"].Should().BeNull();
    }

    // The type a client may send, and that no member has to be sent.
    [Test]
    [Arguments("name", "string")]
    [Arguments("notes", "null,string")]
    [Arguments("ready", "boolean,null")]
    [Arguments("launchedOn", "null,string")]
    public async Task Should_Describe_An_Assigned_Member_As_Its_Value(string member, string types)
    {
        await using var app = await Start(static app => app.MapPatch("/rockets", (PatchRocket patch) => TypedResults.Ok()));
        var schema = ( await Document(app) )["components"]!["schemas"]![$"{nameof(TransformerTests)}{nameof(PatchRocket)}"]!;

        var type = schema["properties"]![member]!["type"]!;
        await string.Join(',', ( type is JsonArray several ? several.Select(static z => z!.ToString()) : [type.ToString()] ).Order(StringComparer.Ordinal)).Should().BeEqualTo(types);
        await ( schema["required"]?.AsArray().Select(static z => z!.ToString()) ?? [] ).Should().BeEquivalentTo(["id"]);
    }

    // The enum is a component of its own, so null goes beside the reference to it.
    [Test]
    public async Task Should_Describe_An_Assigned_Component_By_Its_Reference_Or_Null()
    {
        await using var app = await Start(static app => app.MapPatch("/rockets", (PatchRocket patch) => TypedResults.Ok()));
        var document = await Document(app);
        var kind = document["components"]!["schemas"]![$"{nameof(TransformerTests)}{nameof(PatchRocket)}"]!["properties"]!["kind"]!;

        var options = kind["oneOf"]!.AsArray();
        await options.Should().HaveCount(2);
        await options[0]!["type"]!.ToString().Should().BeEqualTo("null");
        await options[1]!["$ref"]!.ToString().Should().BeEqualTo($"#/components/schemas/{nameof(TransformerTests)}{nameof(RocketKind)}");
    }

    [Test]
    public async Task Should_Describe_Problem_Details_As_They_Are_Written()
    {
        await using var app = await Start(static app => app.MapGet("/problem", () => TypedResults.Ok()).Produces<RejectedProblem>(422));
        var schema = ( await Document(app) )["components"]!["schemas"]![$"{nameof(TransformerTests)}{nameof(RejectedProblem)}"]!;

        var properties = schema["properties"]!.AsObject().Select(static z => z.Key).ToArray();
        await properties.Should().Contain("errors");
        await properties.Should().NotContain("validationErrors");
        await properties.Should().NotContain("extensions");
    }

    private static async Task<JsonNode> Document(WebApplication app)
    {
        using var client = app.GetTestClient();
        return JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation))!;
    }

    private static async Task<WebApplication> Start(Action<IEndpointRouteBuilder> map)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        new OpenApiJoint().Register(await DovetailContext.FromAsync(DovetailContextBuilder.Create([], new Dictionary<object, object>(), [])), builder.Services);
        var app = builder.Build();
        app.MapOpenApi();
        map(app);
        await app.StartAsync(Cancellation);
        return app;
    }

    [JsonConverter(typeof(JsonStringEnumConverter<RocketKind>))]
    public enum RocketKind
    {
        Orbital,
        Suborbital,
    }

    // As the property tracking generator writes a patch request.
    public sealed class PatchRocket
    {
        public required int Id { get; set; }

        [JsonConverter(typeof(AssignedJsonConverter<string>))]
        public Assigned<string> Name { get; set; } = Assigned<string>.Empty();

        [JsonConverter(typeof(AssignedJsonConverter<string>))]
        public Assigned<string?> Notes { get; set; } = Assigned<string?>.Empty();

        [JsonConverter(typeof(AssignedJsonConverter<bool>))]
        public Assigned<bool> Ready { get; set; } = Assigned<bool>.Empty();

        [JsonConverter(typeof(AssignedJsonConverter<DateOnly?>))]
        public Assigned<DateOnly?> LaunchedOn { get; set; } = Assigned<DateOnly?>.Empty();

        [JsonConverter(typeof(AssignedJsonConverter<RocketKind>))]
        public Assigned<RocketKind> Kind { get; set; } = Assigned<RocketKind>.Empty();
    }

    // The name older clients know the errors by.
    public sealed class RejectedProblem : ProblemDetails
    {
        public IReadOnlyDictionary<string, string[]> ValidationErrors { get; set; } = new Dictionary<string, string[]>();
    }
}
