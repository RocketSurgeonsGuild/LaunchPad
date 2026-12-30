using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

using OpenApiSchema = Rocket.Surgery.LaunchPad.Tests.OpenApiSchema;

namespace OpenApi.Tests;

/// <summary>
///     The document of endpoints and controllers an application writes itself says what the server takes and answers, so a client generated
///     from it works.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public partial class HandWrittenEndpointTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments("/minimal/parameters/{Rocket_Id}")]
    [Arguments("/controller/parameters/{Rocket_Id}")]
    public async Task Should_Name_Parameters_As_The_Server_Binds_Them(string path)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var parameters = ( await Document(client) )["paths"]![path]!["get"]!["parameters"]!.AsArray();

        await parameters.Select(it => $"{it!["in"]} {it["name"]}").Order(StringComparer.Ordinal).Should().BeEquivalentTo(["header X-Trace_Id", "path Rocket_Id", "query user_id"]);

        // what a client generated from the document sends
        using var request = new HttpRequestMessage(HttpMethod.Get, path.Replace("{Rocket_Id}", "falcon", StringComparison.Ordinal) + "?user_id=ada") { Headers = { { "X-Trace_Id", "42" } } };
        using var response = await client.SendAsync(request, Cancellation);
        await ( await response.Content.ReadAsStringAsync(Cancellation) ).Should().Contain("falcon ada 42");
    }

    [Test]
    public async Task Should_Have_A_Parameter_For_Each_One_In_A_Path()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var wrong = new List<string>();
        foreach (var (path, item) in ( await Document(client) )["paths"]!.AsObject())
        {
            string[] inPath = [.. PathParameter.Matches(path).Select(it => it.Groups[1].Value)];
            foreach (var (method, operation) in item!.AsObject())
            {
                var described = ( operation!["parameters"]?.AsArray() ?? [] ).Where(it => it!["in"]!.ToString() == "path").Select(it => it!["name"]!.ToString());
                if (!described.Order(StringComparer.Ordinal).SequenceEqual(inPath.Order(StringComparer.Ordinal))) wrong.Add($"{method} {path}");
            }
        }

        await wrong.Should().BeEmpty();
    }

    [Test]
    [Arguments("/controller/cased/{Rocket_Id}", "Rocket_Id")]
    [Arguments("/controller/member/{id}", "id")]
    [Arguments("/controller/unbound/{tenant}/{id}", "tenant, id")]
    [Arguments("/minimal/cased/{Rocket_Id}", "Rocket_Id")]
    [Arguments("/minimal/unbound/{tenant}/{id}", "id, tenant")]
    [Arguments("/minimal/file/{name}.{extension}", "name, extension")]
    public async Task Should_Name_A_Path_Parameter_As_The_Path_Does(string path, string names)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var parameters = ( await Document(client) )["paths"]![path]!["get"]!["parameters"]!.AsArray();

        await parameters.Select(it => it!["name"]!.ToString()).Should().BeEquivalentTo(names.Split(", "));
        await parameters.All(it => it!["in"]!.ToString() == "path" && it["required"]!.GetValue<bool>()).Should().BeTrue();
        using var response = await client.GetAsync(new Uri(path.Replace("{", "", StringComparison.Ordinal).Replace("}", "", StringComparison.Ordinal).Replace("/id", "/7", StringComparison.Ordinal), UriKind.Relative), Cancellation);
        response.EnsureSuccessStatusCode();
    }

    [Test]
    // the only one there is
    [Arguments("post", "/minimal/text", "text/plain", "text/plain")]
    [Arguments("post", "/controller/text", "text/plain", "text/plain")]
    [Arguments("patch", "/minimal/patch", "application/merge-patch+json", "application/merge-patch+json")]
    [Arguments("patch", "/controller/patch", "application/merge-patch+json", "application/merge-patch+json")]
    // beside another
    [Arguments("patch", "/minimal/both", "application/json", "application/json")]
    // the JSON formatter reads application/*+json, so that is what MVC says of a patch type it has no formatter for
    [Arguments("patch", "/controller/both", "application/json, application/*+json", "application/json")]
    // none of them stays without the others
    [Arguments("post", "/controller/unusual", "text/plain, application/merge-patch+json", "text/plain, application/merge-patch+json")]
    public async Task Should_Leave_A_Media_Type_Out_Only_Where_Another_Stays(string method, string path, string request, string response)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var operation = ( await Document(client) )["paths"]![path]![method]!;

        await string.Join(", ", operation["requestBody"]!["content"]!.AsObject().Select(it => it.Key)).Should().BeEqualTo(request);
        await string.Join(", ", operation["responses"]!["200"]!["content"]!.AsObject().Select(it => it.Key)).Should().BeEqualTo(response);
    }

    [Test]
    [Arguments("/minimal/answers")]
    [Arguments("/controller/answers")]
    public async Task Should_Describe_The_Headers_Of_The_Answers_An_Endpoint_Declares(string path)
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var responses = ( await Document(client) )["paths"]![path]!["post"]!["responses"]!;

        await Headers(responses["201"]!).Should().BeEqualTo("Location");
        await Headers(responses["401"]!).Should().BeEqualTo("WWW-Authenticate");
        await responses["401"]!["headers"]!["WWW-Authenticate"]!["description"]!.ToString().Should().BeEqualTo("The authentication schemes the server accepts.");
        // no scope to ask for: nothing names one
        await Headers(responses["403"]!).Should().BeEqualTo("");
    }

    [Test]
    public async Task Should_Give_Each_Action_An_Operation_Id_Of_Its_Own()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();
        var paths = ( await Document(client) )["paths"]!.AsObject();
        var ids = paths.SelectMany(path => path.Value!.AsObject().Select(it => (Key: $"{it.Key} {path.Key}", Id: it.Value!["operationId"]?.ToString()))).Where(it => it.Id is { }).ToDictionary(it => it.Key, it => it.Id!);

        await ids.Values.Distinct(StringComparer.Ordinal).Count().Should().BeEqualTo(ids.Count);
        // one of a kind: the name of the action, as before
        await ids["get /controller/parameters/{Rocket_Id}"].Should().BeEqualTo("Parameters");
        await ids["get /first"].Should().BeEqualTo("FirstList");
        await ids["get /second"].Should().BeEqualTo("SecondList");
        // the same action name twice in one controller
        await ids["get /second/{id}"].Should().BeEqualTo("SecondFind");
        await ids["get /second/{id}/{part}"].Should().BeEqualTo("SecondFind2");
        // what the application says stays
        await ids["get /second/named"].Should().BeEqualTo("FirstOther");
        await ids["get /first/other"].Should().BeEqualTo("FirstOther2");
        await ids["get /controller/renamed"].Should().BeEqualTo("List");
        // an endpoint with several verbs has one name for all of them
        await ids["get /minimal/verbs"].Should().BeEqualTo("MinimalVerbs");
        await ids["put /minimal/verbs"].Should().BeEqualTo("MinimalVerbsPut");
        await ids["get /controller/verbs"].Should().BeEqualTo("ActionVerbs");
        await ids["put /controller/verbs"].Should().BeEqualTo("ActionVerbsPut");
    }

    [Test]
    public async Task Should_Be_A_Valid_Document()
    {
        await using var app = await Start();
        using var client = app.GetTestClient();

        // internal has the operations of the generated hosts in this project
        await OpenApiSchema.Check(client, app.Services, "internal, v1", Cancellation);
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex PathParameter { get; }

    private static string Headers(JsonNode response) => string.Join(", ", response["headers"]?.AsObject().Select(it => it.Key) ?? []);

    private static async Task<JsonNode> Document(HttpClient client) => JsonNode.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation))!;

    private static async Task<WebApplication> Start()
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(HandWrittenEndpointTests).Assembly.GetName().Name });
        builder.WebHost.UseTestServer();
        // the application's own transformer, which runs after LaunchPad's: its ID is the one another action gets by default
        builder.Services.ConfigureAll<Microsoft.AspNetCore.OpenApi.OpenApiOptions>(
            options => options.AddOperationTransformer(
                (operation, context, _) =>
                {
                    if (context.Description.RelativePath is "controller/renamed") operation.OperationId = "List";
                    return Task.CompletedTask;
                }
            )
        );
        builder.Services.AddControllers(options => options.InputFormatters.Insert(0, new TextFormatter())).ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new OnlyHandWritten()));
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapOpenApi();
        app.MapControllers();
        var minimal = app.MapGroup("minimal");
        minimal.MapGet("parameters/{Rocket_Id}", (string Rocket_Id, string user_id, [FromHeader(Name = "X-Trace_Id")] string trace) => $"{Rocket_Id} {user_id} {trace}");
        minimal.MapGet("cased/{Rocket_Id}", ([FromRoute(Name = "rocket_id")] string id) => id);
        minimal.MapGet("unbound/{tenant}/{id:int}", (int id) => id);
        minimal.MapGet("file/{name}.{extension}", (HttpContext context) => context.Request.Path.Value);
        minimal.MapMethods("verbs", ["GET", "PUT"], () => "verbs").WithName("MinimalVerbs");
        minimal.MapPost("text", (HttpRequest request) => TypedResults.Text("read")).Accepts<string>("text/plain").Produces<string>(200, "text/plain");
        minimal.MapPatch("patch", (HttpRequest request) => TypedResults.Text("{}")).Accepts<string>("application/merge-patch+json").Produces<string>(200, "application/merge-patch+json");
        minimal.MapPatch("both", (HttpRequest request) => TypedResults.Text("{}")).Accepts<string>("application/json", "application/merge-patch+json").Produces<string>(200, "application/json", "text/plain");
        minimal
           .MapPost("answers", () => TypedResults.Created("/minimal/answers/1"))
           .Produces(StatusCodes.Status401Unauthorized)
           .Produces(StatusCodes.Status403Forbidden);
        await app.StartAsync(Cancellation);
        return app;
    }
}
