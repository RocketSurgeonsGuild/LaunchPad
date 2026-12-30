using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

using static AspNetCore.Tests.OpenApi.ParameterCase;

using OpenApiSchema = Rocket.Surgery.LaunchPad.Tests.OpenApiSchema;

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
                // ASP.NET Core takes a type with a TryParse method for a string where no attribute says it is in the query.
                if (document == "minimal-inferred" && parameter.Name is "Int128*" or "UInt128*" or "BigInteger*" or "Half*") expected = "string";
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

        await Describe(schema).Should().BeEqualTo("{State: string(None|InOrbit|Landed), Crew: integer:uint16, Rockets: [string:uuid], Weights: {*: integer:uint16}, Pairs: [anything]}");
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

    // An alphabetic value is a string as the enum's names are, and a number isn't one of them.
    [Test]
    [Arguments("/{value:alpha}", "string(None|InOrbit|Landed)")]
    [Arguments("/{value:int}", "integer:int32")]
    public async Task Should_List_The_Names_Of_An_Enum_Beside_A_Route_Constraint(string pattern, string expected)
    {
        await using var app = await Start(endpoints => endpoints.MapGet(pattern, ([FromRoute] Orbit value) => $"{value}"));

        await Describe(Value(await Operation(app, Document))).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Describe_Parameters_By_The_Names_Of_Their_Attributes()
    {
        await using var app = await Start(
            endpoints => endpoints.MapPost(
                "/",
                ([FromQuery(Name = "where")] Orbit orbit, [FromHeader(Name = "x-crew")] RocketNumber[] crew, [FromForm(Name = "state")] Orbit? state) => $"{orbit}{crew.Length}{state}"
            )
        );

        var operation = await Operation(app, Document);

        await operation["parameters"]!.AsArray()
             .Select(z => $"{z!["name"]}: {Describe(z["schema"]!)}")
             .Append(Describe(operation["requestBody"]!["content"]!["application/x-www-form-urlencoded"]!["schema"]!))
             .Should()
             .BeEquivalentTo(["where: string(None|InOrbit|Landed)", "x-crew: [string]", "{state: string(None|InOrbit|Landed)}"], CollectionOrdering.Matching);
    }

    // A struct that can't be compared too.
    [Test]
    public async Task Should_Describe_A_Default_Value_Of_Any_Struct()
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery, DefaultValue(typeof(Coordinate), "3")] Coordinate value) => $"{value.X}"));

        await Value(await Operation(app, Document))["default"]!.ToString().Should().BeEqualTo("3");
    }

    // The number behind it is too large for a long.
    [Test]
    public async Task Should_Name_The_Default_Value_Of_An_Enum_Of_Large_Numbers()
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Large? value = Large.Last, [FromQuery] ulong number = ulong.MaxValue) => $"{value}{number}"));

        var parameters = ( await Operation(app, Document) )["parameters"]!.AsArray();

        await parameters.Select(z => z!["schema"]!["default"]!.ToString()).Should().BeEquivalentTo(["Last", "18446744073709551615"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Should_Say_What_The_Attributes_Of_An_Enum_Say()
    {
#pragma warning disable CS0618 // The enum is obsolete, which is what the document says.
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Retired value) => $"{value}"));
#pragma warning restore CS0618

        var schema = Value(await Operation(app, Document));

        await schema["description"]!.ToString().Should().BeEqualTo("No longer flown.");
        await schema["deprecated"]!.GetValue<bool>().Should().BeTrue();
    }

    // A description that never ends would take the process down, not only the document.
    [Test]
    public async Task Should_Describe_A_Collection_Of_Itself()
    {
        await using var app = await Start(configure: builder => builder.Services.AddOpenApi("tree", options => options.ShouldInclude = z => z.RelativePath == "parameters/tree"));

        var parameters = ( await Operation(app, "tree") )["parameters"]!.AsArray();

        await parameters.Select(z => Describe(z!["schema"]!)).Should().BeEquivalentTo(["[anything]", "{*: anything}"], CollectionOrdering.Matching);
    }

    // What the application's context says of a type that takes the place of others is not about them.
    [Test]
    public async Task Should_Describe_Parameters_Where_A_Context_Declares_A_Type_It_Replaces_One_With()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", ([FromQuery] ushort[] crew, [FromQuery] Orbit orbit = Orbit.Landed) => $"{orbit}{crew.Length}"),
            builder => builder.Services.AddJsonTypeInfoResolver(BaseTypesJsonContext.Default)
        );

        var parameters = ( await Operation(app, Document) )["parameters"]!.AsArray();

        await parameters.Select(z => Describe(z!["schema"]!)).Should().BeEquivalentTo(["[integer:uint16]", "string(None|InOrbit|Landed)"], CollectionOrdering.Matching);
        await parameters[1]!["schema"]!["default"]!.ToString().Should().BeEqualTo("Landed");
    }

    // Another library's provider may add parameters after ASP.NET Core's.
    [Test]
    public async Task Should_Describe_A_Parameter_Another_Provider_Adds()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", () => "ok"),
            builder => builder.Services.AddSingleton<IApiDescriptionProvider, OrbitProvider>()
        );

        await Describe(Value(await Operation(app, Document))).Should().BeEqualTo("string(None|InOrbit|Landed)");
    }

    // The rules of a domain primitive are in the document whether or not an attribute says where the parameter comes from.
    [Test]
    public async Task Should_Leave_A_Domain_Primitive_To_Its_Own_Description()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/{inferred}", (PadCode inferred, [FromQuery] PadCode query, PadCode? optional, [AsParameters] PadFilter filter) => $"{inferred}{query}{optional}{filter.Pad}")
        );

        var parameters = ( await Operation(app, Document) )["parameters"]!.AsArray();

        await parameters.Should().HaveCount(4);
        await parameters.Select(z => z!["schema"]!["maxLength"]?.ToString()).Should().BeEquivalentTo(["12", "12", "12", "12"]);
    }

    // The items of an array share the schema of a type another operation has in its body, and must not change it.
    [Test]
    public async Task Should_Not_Change_The_Schema_Of_A_Type_For_An_Array_Of_It()
    {
        await using var app = await Start(
            endpoints =>
            {
                endpoints.MapGet("/items", ([FromQuery] RocketNumber?[] values) => $"{values.Length}").WithGroupName(Document);
                endpoints.MapGet("/number", ([FromQuery] int value) => $"{value}").WithGroupName(Document);
                endpoints.MapGet("/numbers", ([FromQuery] ushort[] values) => $"{values.Length}").WithGroupName(Document);
                return endpoints.MapPost("/", ([FromBody] RocketNumber value) => $"{value}");
            },
            builder =>
            {
                builder.Services.AddJsonTypeInfoResolver(DeclaredJsonContext.Default);
                builder.Services.PostConfigure<Microsoft.AspNetCore.OpenApi.OpenApiOptions>(Document, options => options.CreateSchemaReferenceId = type => type.Type.Name);
            }
        );
        using var client = app.GetTestClient();

        var paths = ( await Read(client, Document) )["paths"]!;

        using var _ = Assert.Multiple();
        await Assert.That(Describe(paths["/"]!["post"]!["requestBody"]!["content"]!["application/json"]!["schema"]!)).IsEqualTo("{value: integer:int32}");
        await Assert.That(paths["/items"]!["get"]!["parameters"]![0]!["schema"]!["items"]!["oneOf"]!.AsArray().Count).IsEqualTo(2);
        await Assert.That(Describe(Value(paths["/number"]!["get"]!))).IsEqualTo("integer:int32");
        await Assert.That(Describe(Value(paths["/numbers"]!["get"]!))).IsEqualTo("[integer:uint16]");
    }

    // A document of the application's own schema names: the parameters of a type without metadata must not share one.
    [Test]
    public async Task Should_Describe_Parameters_In_Place_Whatever_Names_The_Application_Gives_Schemas()
    {
        await using var app = await Start(
            endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit, [FromQuery] Small small) => $"{orbit}{small}"),
            builder => builder.Services.PostConfigure<Microsoft.AspNetCore.OpenApi.OpenApiOptions>(Document, options => options.CreateSchemaReferenceId = type => type.Type.Name)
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

    // System.Text.Json writes what an object holds with the metadata of a base type, and the types that take the place of a parameter's own are
    // base types of it. Other options are made of the HTTP JSON options too: SignalR's have each of their resolvers.
    [Test]
    [Arguments("copied")]
    [Arguments("each resolver")]
    [Arguments("wrapped")]
    public async Task Should_Not_Make_A_Type_Json_In_Options_Made_Of_The_Http_Ones(string made)
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit, [FromQuery] Orbit[] orbits) => $"{orbit}{orbits}"));
        await Operation(app, Document);
        var http = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
        var options = new JsonSerializerOptions(http);
        if (made == "wrapped") options = new() { TypeInfoResolver = http.TypeInfoResolver!.WithAddedModifier(static _ => { }) };
        if (made == "each resolver")
        {
            options = new();
            foreach (var resolver in http.TypeInfoResolverChain) options.TypeInfoResolverChain.Add(resolver);
        }

        object[] values = [Orbit.InOrbit, new[] { Orbit.InOrbit }, new Version(1, 2), new Coordinate(1)];

        await values.Where(z => Writes(z, http) || Writes(z, options)).Should().BeEmpty();

        static bool Writes(object value, JsonSerializerOptions options)
        {
            try
            {
                JsonSerializer.Serialize(new Dictionary<string, object> { ["value"] = value }, options.GetTypeInfo<Dictionary<string, object>>());
                return true;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }
    }

    // The types that take the place of a parameter's own are no more JSON than it is.
    [Test]
    [Arguments(typeof(IComparable))]
    [Arguments(typeof(ValueType))]
    [Arguments(typeof(Array))]
    public async Task Should_Not_Describe_A_Response_Of_A_Type_It_Replaces_One_With(Type type)
    {
        await using var app = await Start(endpoints => endpoints.MapGet("/", ([FromQuery] Orbit orbit) => Results.Ok(orbit)).Produces(200, type));
        using var client = app.GetTestClient();

        using var document = await client.GetAsync(new Uri($"/openapi/{Document}.json", UriKind.Relative), Cancellation);

        await document.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError);
        await ( await document.Content.ReadAsStringAsync(Cancellation) ).Should().Contain($"No JSON context declares {type}");
    }

    // Only a context can say what is in it: LPAD1030 reports it. The endpoint itself needs none.
    public static IEnumerable<Func<(string Case, Delegate Handler, string Type)>> Forms()
    {
        yield return () => ("class", ([FromForm] ParametersFormController.Launch launch) => $"{launch.Crew}", nameof(ParametersFormController.Launch));
        yield return () => ("class with a name", ([FromForm(Name = "launch")] ParametersFormController.Launch value) => $"{value.Crew}", nameof(ParametersFormController.Launch));
        yield return () => ("list with a name", ([FromForm(Name = "crew-numbers")] List<ushort>? value) => $"{value?.Count}", "UInt16");
    }

    [Test]
    [MethodDataSource(nameof(Forms))]
    public async Task Should_Not_Describe_A_Form_A_Minimal_Api_Endpoint_Maps_To_An_Object(string @case, Delegate handler, string type)
    {
        await using var app = await Start(endpoints => endpoints.MapPost("/", handler).DisableAntiforgery());
        using var client = app.GetTestClient();

        using var response = await client.PostAsync(new Uri("/", UriKind.Relative), new FormUrlEncodedContent([KeyValuePair.Create("Crew", "7"), KeyValuePair.Create("launch.Crew", "7")]), Cancellation);
        using var document = await client.GetAsync(new Uri($"/openapi/{Document}.json", UriKind.Relative), Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK).Because(@case);
        await document.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError).Because(@case);
        await ( await document.Content.ReadAsStringAsync(Cancellation) ).Should().Contain(type);
    }

    [Test]
    public async Task Should_Describe_A_Form_Of_A_Type_A_Context_Declares()
    {
        await using var app = await Start(
            endpoints => endpoints.MapPost("/", ([FromForm] ParametersFormController.Launch launch) => $"{launch.Crew}"),
            builder => builder.Services.AddJsonTypeInfoResolver(DeclaredJsonContext.Default)
        );

        var schema = ( await Operation(app, Document) )["requestBody"]!["content"]!["application/x-www-form-urlencoded"]!["schema"]!;

        await Describe(schema).Should().Contain("crew: integer:uint16");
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
    [JsonSerializable(typeof(ParametersFormController.Launch))]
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
        public List<KeyValuePair<string, ushort>>? Pairs { get; set; }
    }
}

// [DefaultValue] makes one with the converter.
[TypeConverter(typeof(CoordinateConverter))]
public readonly record struct Coordinate(int X)
{
    public static bool TryParse(string? text, out Coordinate value)
    {
        var parsed = int.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, out var x);
        value = new(x);
        return parsed;
    }

    public override string ToString() => X.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class CoordinateConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

    public override object ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value) =>
        Coordinate.TryParse(value as string, out var coordinate) ? coordinate : throw new FormatException();
}

[Rocket.Surgery.LaunchPad.Primitives.StringPrimitive]
[Rocket.Surgery.LaunchPad.Primitives.MaxLength(12)]
public readonly partial record struct PadCode;

public readonly record struct PadFilter(PadCode Pad);

public enum Large : ulong { First, Last = ulong.MaxValue }

[Description("No longer flown.")]
[Obsolete("Use another.")]
public enum Retired { Shuttle }

public sealed class Tree : List<Tree>;

public sealed class Forest : Dictionary<string, Forest>;

[ApiController]
public sealed class TreeController : ControllerBase
{
    [HttpGet("parameters/tree")]
    public IActionResult Get([FromQuery] Tree tree, [FromQuery] Forest forest) => Ok($"{tree.Count}{forest.Count}");
}

public sealed record Filter(IComparable Value, Array Values);

[JsonSerializable(typeof(Filter))]
internal sealed partial class BaseTypesJsonContext : JsonSerializerContext;

public sealed class OrbitProvider(IModelMetadataProvider metadata) : IApiDescriptionProvider
{
    public int Order => -5000;

    public void OnProvidersExecuting(ApiDescriptionProviderContext context) { }

    public void OnProvidersExecuted(ApiDescriptionProviderContext context)
    {
        foreach (var description in context.Results.Where(z => z.ActionDescriptor is not Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor))
        {
            description.ParameterDescriptions.Add(new() { Name = "orbit", Type = typeof(Orbit), ModelMetadata = metadata.GetMetadataForType(typeof(Orbit)), Source = BindingSource.Query });
        }
    }
}
