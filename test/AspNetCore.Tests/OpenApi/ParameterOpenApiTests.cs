using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

using static AspNetCore.Tests.OpenApi.ParameterCase;

namespace AspNetCore.Tests.OpenApi;

/// <summary>
///     An application wired by its joints describes the route, query, header and form parameters of a type no JSON context declares, by what the
///     endpoint takes for them, and a type that is JSON still needs a context.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public partial class ParameterOpenApiTests
{
    private const string Document = "one";

    private static readonly string[] MinimalApis = ["minimal-query", "minimal-inferred", "minimal-route", "minimal-header", "minimal-form", "minimal-members"];
    private static readonly string[] Controllers = ["mvc-query", "mvc-route", "mvc-header", "mvc-form"];

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // Every document lists all of the cases, so one of them that can't be described fails it.
    [Test]
    public async Task Should_Describe_What_Every_Endpoint_Takes()
    {
        await using var app = await StartAll();
        using var client = app.GetTestClient();

        var documents = await Task.WhenAll(MinimalApis.Concat(Controllers).Select(async z => (Name: z, Paths: await Described(client, z))));

        using var _ = Assert.Multiple();
        foreach (var (document, paths) in documents)
        {
            foreach (var parameter in All)
            {
                var expected = document.StartsWith("mvc", StringComparison.Ordinal) ? parameter.Controller : parameter.MinimalApi;
                if (expected is null || ( document == "minimal-route" && expected.StartsWith('[') )) continue;
                await Assert.That(paths.GetValueOrDefault(parameter.Path)).IsEqualTo(expected).Because($"{parameter.Name} in {document}");
            }
        }
    }

    // What the documents say is what the endpoints take.
    [Test]
    public async Task Should_Take_What_The_Document_Says()
    {
        await using var app = await StartAll();
        using var client = app.GetTestClient();

        var answers = await Task.WhenAll(
            from document in MinimalApis.Concat(Controllers)
            let isController = document.StartsWith("mvc", StringComparison.Ordinal)
            from parameter in All
            let description = isController ? parameter.Controller : parameter.MinimalApi
            where description is { } && !( document == "minimal-route" && description.StartsWith('[') )
            select Send(client, document, parameter.Path, isController ? parameter.ControllerSample : parameter.Sample)
        );

        await answers.Where(z => z.Status != HttpStatusCode.OK || z.Text is "" or "null" or "[]").Should().BeEmpty();
    }

    // Both parse the names in C#, whatever a JSON converter would write; the numbers behind them too, which no document says.
    [Test]
    [Arguments("minimal/query", "InOrbit", "InOrbit")]
    [Arguments("minimal/query", "Landed", "Landed")]
    [Arguments("minimal/query", "5", "Landed")]
    [Arguments("minimal/query", "inOrbit", null)]
    [Arguments("mvc/query", "InOrbit", "InOrbit")]
    [Arguments("mvc/query", "5", "Landed")]
    [Arguments("mvc/query", "inOrbit", "InOrbit")]
    public async Task Should_Take_An_Enum_By_The_Names_The_Document_Lists(string path, string value, string? taken)
    {
        await using var app = await StartAll();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(new Uri($"/{path}/Enum?value={value}", UriKind.Relative), Cancellation);

        await ( response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync(Cancellation) : null ).Should().BeEqualTo(taken);
    }

    [Test]
    public async Task Should_Describe_The_Members_Of_A_Form_An_Action_Reads()
    {
        await using var app = await Start(configure: builder => builder.Services.AddOpenApi("form", options => options.ShouldInclude = z => z.RelativePath == "parameters/Form"));

        var schema = ( await Operation(app, "form") )["requestBody"]!["content"]!["application/x-www-form-urlencoded"]!["schema"]!;

        await Describe(schema).Should().BeEqualTo("{State: string(None|InOrbit|Landed), Crew: integer:uint16, Rockets: [string:uuid], Weights: {*: integer:uint16}}");
    }

    [Test]
    public async Task Should_Describe_Default_Values_Constraints_And_Rules()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet(
                "/{number:min(3)}",
                (
                    [FromRoute] ushort number,
                    [FromQuery, Description("Where it is.")] Orbit orbit = Orbit.InOrbit,
                    [FromQuery] Orbit? nullable = Orbit.Landed,
                    [FromQuery] Stages stages = Stages.First | Stages.Second,
                    [FromQuery] Guid? id = null,
                    [FromQuery, Range(1, 10)] uint crew = 7,
                    [FromQuery, MinLength(1), MaxLength(3)] Guid[]? ids = null,
                    [FromQuery, DefaultValue(new[] { Orbit.None })] Orbit[]? orbits = null
                ) => $"{number}{orbit}{nullable}{stages}{id}{crew}{ids}{orbits}"
            )
        );

        var parameters = ( await Operation(app, Document) )["parameters"]!.AsArray().ToDictionary(z => z!["name"]!.ToString(), z => z!);

        using var _ = Assert.Multiple();
        await Assert.That(parameters["number"]["schema"]!["minimum"]!.ToString()).IsEqualTo("3");
        await Assert.That(parameters["orbit"]["description"]!.ToString()).IsEqualTo("Where it is.");
        await Assert.That(parameters["orbit"]["schema"]!["default"]!.ToString()).IsEqualTo("InOrbit");
        await Assert.That(parameters["nullable"]["schema"]!["default"]!.ToString()).IsEqualTo("Landed");
        await Assert.That(parameters["stages"]["schema"]!["default"]!.ToString()).IsEqualTo("First, Second");
        await Assert.That(parameters["crew"]["schema"]!["default"]!.ToJsonString()).IsEqualTo("7");
        await Assert.That(parameters["crew"]["schema"]!["maximum"]!.ToString()).IsEqualTo("10");
        await Assert.That(parameters["ids"]["schema"]!["minItems"]!.ToString()).IsEqualTo("1");
        await Assert.That(parameters["ids"]["schema"]!["maxItems"]!.ToString()).IsEqualTo("3");
        await Assert.That(parameters["ids"]["schema"]!["maxLength"]).IsNull();
        await Assert.That(parameters.Values.Where(z => z["required"]?.GetValue<bool>() == true).Select(z => z["name"]!.ToString())).IsEquivalentTo(["number"]);
    }

    // A document of the application's own schema names: the parameters of a type without metadata must not share one.
    [Test]
    public async Task Should_Describe_Parameters_In_Place_Whatever_Names_The_Application_Gives_Schemas()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit, [FromQuery] Small small) => $"{orbit}{small}"),
            builder => builder.Services.Configure<Microsoft.AspNetCore.OpenApi.OpenApiOptions>(Document, options => options.CreateSchemaReferenceId = type => type.Type.Name)
        );

        await ( await Operation(app, Document) )["parameters"]!.AsArray()
             .Select(z => Describe(z!["schema"]!))
             .Should()
             .BeEquivalentTo(["string(None|InOrbit|Landed)", "string(A|B)"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Describe_A_Type_As_The_Context_That_Declares_It_Does()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", ([FromQuery] RocketNumber number, [FromQuery] RocketNumber? nullable, [FromQuery] RocketName name) => $"{number}{nullable}{name}"),
            builder => builder.Services.AddJsonTypeInfoResolver(DeclaredJsonContext.Default)
        );

        await ( await Operation(app, Document) )["parameters"]!.AsArray()
             .Select(z => Describe(z!["schema"]!))
             .Should()
             .BeEquivalentTo(["{value: integer:int32}", "{value: integer:int32}", "string"], CollectionOrdering.Matching);
    }

    // ASP.NET Core writes the names in C# for an enum parameter, whatever its converter writes, but not for the items of an array.
    [Test]
    public async Task Should_Describe_An_Enum_A_Context_Declares()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", ([FromQuery] Renamed value, [FromQuery] Renamed? nullable, [FromQuery] Renamed[] items) => $"{value}{nullable}{items}"),
            builder => builder.Services.AddJsonTypeInfoResolver(DeclaredJsonContext.Default)
        );

        await ( await Operation(app, Document) )["parameters"]!.AsArray()
             .Select(z => Describe(z!["schema"]!))
             .Should()
             .BeEquivalentTo(["anything(InOrbit)", "anything(InOrbit)", "[anything(orbiting)]"], CollectionOrdering.Matching);
    }

    // The same type as a parameter doesn't make it JSON: LPAD1030 and LPAD1055 report each of these, and neither the document nor a Minimal API
    // endpoint works without a context.
    [Test]
    [Arguments("/body", "POST")]
    [Arguments("/response", "GET")]
    [Arguments("/array", "GET")]
    public async Task Should_Still_Need_A_Context_For_Json(string path, string method)
    {
        await using var app = await Start(
            endpoints =>
            {
                // The type of a parameter no context declares.
                endpoints.MapGet("/works", ([FromQuery] Orbit orbit, [FromQuery] Orbit[] orbits) => $"{orbit}{orbits.Length}");
                return path switch
                {
                    "/body" => endpoints.MapPost(path, ([FromQuery] Orbit query, [FromBody] Orbit body) => $"{query}{body}"),
                    "/response" => endpoints.MapGet(path, ([FromQuery] Orbit orbit) => TypedResults.Ok(orbit)),
                    _ => endpoints.MapGet(path, ([FromQuery] Orbit[] orbits) => TypedResults.Ok(orbits)),
                };
            }
        );
        using var client = app.GetTestClient();

        using var document = await client.GetAsync(new Uri($"/openapi/{Document}.json", UriKind.Relative), Cancellation);
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{path}?query=InOrbit&orbit=InOrbit&orbits=InOrbit") { Content = method == "POST" ? new StringContent("1", null, "application/json") : null };
        using var response = await client.SendAsync(request, Cancellation);

        using var _ = Assert.Multiple();
        await Assert.That(document.StatusCode).IsEqualTo(HttpStatusCode.InternalServerError);
        await Assert.That(await document.Content.ReadAsStringAsync(Cancellation)).Contains("JsonTypeInfo metadata for type").And.Contains(nameof(Orbit));
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.InternalServerError);
    }

    // The types that take the place of a parameter's own are no more JSON than it is.
    [Test]
    [Arguments(typeof(IComparable))]
    [Arguments(typeof(Array))]
    public async Task Should_Not_Describe_A_Response_Of_A_Type_It_Replaces_One_With(Type type)
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit) => Results.Ok(orbit)).Produces(200, type));
        using var client = app.GetTestClient();

        using var document = await client.GetAsync(new Uri($"/openapi/{Document}.json", UriKind.Relative), Cancellation);

        await document.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        await ( await document.Content.ReadAsStringAsync(Cancellation) ).Should().Contain($"No JSON context declares {type}");
    }

    // Only a context can say what is in it: LPAD1030 reports it.
    [Test]
    public async Task Should_Not_Describe_A_Form_A_Minimal_Api_Endpoint_Maps_To_An_Object()
    {
        await using var app = await Start(endpoints => endpoints.MapPost("/", ([FromForm] ParametersFormController.Launch launch) => launch.Crew));
        using var client = app.GetTestClient();

        using var document = await client.GetAsync(new Uri($"/openapi/{Document}.json", UriKind.Relative), Cancellation);

        await document.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        await ( await document.Content.ReadAsStringAsync(Cancellation) ).Should().Contain(nameof(ParametersFormController.Launch));
    }

    // Whatever else reads the API explorer still finds the type.
    [Test]
    public async Task Should_Keep_The_Type_In_The_Api_Explorer()
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit) => $"{orbit}"));

        var parameter = app.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
                           .ApiDescriptionGroups.Items.Single(z => z.GroupName == Document)
                           .Items.Single()
                           .ParameterDescriptions.Single();

        await parameter.ModelMetadata.ModelType.Should().BeEqualTo(typeof(Orbit));
        await parameter.ParameterDescriptor.ParameterType.Should().BeEqualTo(typeof(Orbit));
    }

    private static Task<WebApplication> StartAll() =>
        Build(
            endpoints =>
            {
                foreach (var parameter in All.Where(z => z.MinimalApi is { })) parameter.Map(endpoints);
            },
            builder =>
            {
                foreach (var document in MinimalApis.Concat(Controllers)) builder.Services.AddOpenApi(document);
                var controllers = new ParameterControllers();
                builder.Services.AddControllers(options => options.Conventions.Add(controllers)).ConfigureApplicationPartManager(manager => manager.FeatureProviders.Add(controllers));
            }
        );

    // The endpoint a test maps last is in the one document it asks for, by itself.
    private static Task<WebApplication> Start(Func<IEndpointRouteBuilder, IEndpointConventionBuilder>? map = null, Action<WebApplicationBuilder>? configure = null) =>
        Build(
            endpoints => map?.Invoke(endpoints).WithMetadata(new EndpointGroupNameAttribute(Document)),
            builder =>
            {
                builder.Services.AddOpenApi(Document, options => options.ShouldInclude = z => z.GroupName == Document);
                configure?.Invoke(builder);
            }
        );

    private static async Task<WebApplication> Build(Action<IEndpointRouteBuilder> map, Action<WebApplicationBuilder> configure)
    {
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(ParameterOpenApiTests).Assembly.GetName().Name }
        );
        builder.WebHost.UseTestServer();
        configure(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapControllers();
        app.MapOpenApi();
        map(app);
        await app.StartAsync(Cancellation);
        return app;
    }

    private static async Task<(string Path, HttpStatusCode Status, string Text)> Send(HttpClient client, string document, string name, string value)
    {
        var path = $"/{document.Replace('-', '/')}/{name}";
        using var request = document.Split('-')[1] switch
        {
            "route" => new HttpRequestMessage(HttpMethod.Get, $"{path}/{Uri.EscapeDataString(value)}"),
            "header" => new HttpRequestMessage(HttpMethod.Get, path) { Headers = { { "value", value } } },
            "form" => new HttpRequestMessage(HttpMethod.Post, path) { Content = new FormUrlEncodedContent([KeyValuePair.Create("value", value)]) },
            _ => new HttpRequestMessage(HttpMethod.Get, $"{path}?value={Uri.EscapeDataString(value)}"),
        };
        using var response = await client.SendAsync(request, Cancellation);
        return ($"{path} {value}", response.StatusCode, await response.Content.ReadAsStringAsync(Cancellation));
    }

    /// <summary>How a document, which matches the official schema, describes the value of each endpoint, by the name of its case.</summary>
    private static async Task<Dictionary<string, string>> Described(HttpClient client, string document) =>
        ( await Read(client, document) )["paths"]!
       .AsObject()
       // A controller of another test is in no group, and so in every document.
       .Where(z => z.Key.StartsWith($"/{document.Replace('-', '/')}/", StringComparison.Ordinal))
       .ToDictionary(z => z.Key.Split('/')[3], z => Describe(Value(z.Value!.AsObject().Single().Value!)), StringComparer.Ordinal);

    private static JsonNode Value(JsonNode operation) =>
        operation["parameters"] is JsonArray parameters
            ? parameters.Single()!["schema"]!
            : operation["requestBody"]!["content"]!["application/x-www-form-urlencoded"]!["schema"]!["properties"]!["value"]!;

    private static async Task<JsonNode> Operation(WebApplication app, string document)
    {
        using var client = app.GetTestClient();
        return ( await Read(client, document) )["paths"]!.AsObject().Single().Value!.AsObject().Single().Value!;
    }

    // Every reference in it is replaced by what it refers to.
    private static async Task<JsonNode> Read(HttpClient client, string document)
    {
        using var response = await client.GetAsync(new Uri($"/openapi/{document}.json", UriKind.Relative), Cancellation);
        var json = await response.Content.ReadAsStringAsync(Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK).Because(json);
        await OpenApiSchema.Errors(json).Should().BeEmpty();
        var root = JsonNode.Parse(json)!;
        return OpenApiDocuments.Resolve(root, root);
    }

    // A schema in short: type, null, format and the values it lists. An array is in brackets and an object lists its properties.
    private static string Describe(JsonNode schema)
    {
        var types = schema["type"] is JsonArray several ? several.Select(z => z!.ToString()).ToArray() : [schema["type"]?.ToString() ?? "anything"];
        // ASP.NET Core says of every number that it can be a string of digits too
        var type = types.FirstOrDefault(z => z is not "null" and not "string") ?? "string";
        if (type == "array") return $"[{Describe(schema["items"]!)}]";
        if (type == "object")
        {
            var members = ( schema["properties"]?.AsObject() ?? [] ).Select(z => $"{z.Key}: {Describe(z.Value!)}");
            return $"{{{string.Join(", ", schema["additionalProperties"] is JsonObject any ? members.Append($"*: {Describe(any)}") : members)}}}";
        }

        return type
          + ( types.Contains("null") ? "?" : "" )
          + ( schema["format"] is { } format ? $":{format}" : "" )
          + ( schema["enum"] is JsonArray values ? $"({string.Join('|', values.Select(z => z?.ToString() ?? "null"))})" : "" );
    }

    [JsonSerializable(typeof(RocketNumber))]
    [JsonSerializable(typeof(Renamed[]))]
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
    private sealed partial class DeclaredJsonContext : JsonSerializerContext;
}

[ApiController]
public class ParametersFormController : ControllerBase
{
    [HttpPost("parameters/Form")] public IActionResult Post([FromForm] Launch launch) => Content($"{launch.State}");

    public class Launch
    {
        public Orbit State { get; set; }
        public ushort Crew { get; set; }
        public List<Guid>? Rockets { get; set; }
        public Dictionary<string, ushort>? Weights { get; set; }
    }
}
