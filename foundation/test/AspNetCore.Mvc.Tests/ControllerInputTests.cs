using System.Net;
using System.Text;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

namespace AspNetCore.Mvc.Tests;

/// <summary>
///     What a controller answers for a request it can't read (400), one that breaks a rule (422) and one without the entity tag it needs
///     (428). None of them reaches its handler.
/// </summary>
public class ControllerInputTests
{
    private const string Valid = """{"name":"Falcon","crew":3,"engine":{"model":"Merlin"}}""";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Handle_A_Valid_Request()
    {
        await using var app = await Start();

        var (status, _) = await Edit(app, Valid);

        await status.Should().BeEqualTo(HttpStatusCode.OK);
        await Handlers(app).Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("{", new[] { "", "$" })]
    [Arguments("", new[] { "" })]
    [Arguments("null", new[] { "" })]
    [Arguments("[]", new[] { "", "$" })]
    [Arguments("""{"name":"Falcon","crew":"many"}""", new[] { "", "$.crew" })]
    [Arguments("""{"name":{},"crew":3}""", new[] { "", "$.name" })]
    // The body can't be read, whatever else is wrong with it.
    [Arguments("""{"name":"","crew":"many"}""", new[] { "", "$.crew" })]
    public async Task Should_Answer_400_For_A_Body_It_Cannot_Read(string body, string[] keys)
    {
        await using var app = await Start();

        var answer = await Edit(app, body);

        await IsBadRequest(app, answer);
        // What is wrong, by its place in the body, and nothing about the action's parameter.
        await answer.Problem!["errors"]!.AsObject().Select(x => x.Key).Should().BeEquivalentTo(keys);
        await answer.Problem.ToJsonString().Should().NotContain("__body");
    }

    [Test]
    [Arguments("{", HttpStatusCode.BadRequest)]
    [Arguments("", HttpStatusCode.BadRequest)]
    [Arguments("null", HttpStatusCode.BadRequest)]
    [Arguments("""{"pad":"one"}""", HttpStatusCode.BadRequest)]
    [Arguments("""{"pad":0}""", HttpStatusCode.UnprocessableEntity)]
    [Arguments("{}", HttpStatusCode.UnprocessableEntity)]
    [Arguments("""{"pad":1}""", HttpStatusCode.OK)]
    public async Task Should_Answer_For_A_Request_That_Is_A_Value_Type(string body, HttpStatusCode status)
    {
        await using var app = await Start();

        await ( await Send(app, HttpMethod.Post, "api/crafts/move", body) ).Status.Should().BeEqualTo(status);
        await Handlers(app).Should().BeEqualTo(status == HttpStatusCode.OK ? 1 : 0);
    }

    // The application's settings are for its own actions: a generated one sends no request that wasn't read.
    [Test]
    [Arguments("PUT", "api/crafts/one", Valid)]
    [Arguments("PUT", "api/crafts/1", "{")]
    [Arguments("PUT", "api/crafts/1", "")]
    [Arguments("PUT", "api/crafts/1", "null")]
    [Arguments("POST", "api/crafts/move", "")]
    [Arguments("POST", "api/crafts/move", "{")]
    [Arguments("GET", "api/crafts/1?count=many", null)]
    public async Task Should_Answer_400_Whatever_The_Application_Sets_For_Its_Own_Actions(string method, string url, string? body)
    {
        await using var app = await Start(
            services => services
                       .Configure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = true)
                       .Configure<MvcOptions>(options => options.AllowEmptyInputInBodyModelBinding = true)
        );

        await IsBadRequest(app, await Send(app, new(method), url, body, ("X-Pad", "1"), ("If-Match", "\"1\"")));

        var document = await app.GetTestClient().GetFromJsonAsync<JsonObject>(new Uri("openapi/internal.json", UriKind.Relative), Cancellation);
        await document!["paths"]!["/api/crafts/{id}"]!["put"]!["requestBody"]!["required"]!.GetValue<bool>().Should().BeTrue();
    }

    [Test]
    public async Task Should_Answer_415_For_A_Body_Of_Another_Type()
    {
        await using var app = await Start();
        using var content = new StringContent("name=Falcon", Encoding.UTF8, "application/x-www-form-urlencoded");

        using var response = await app.GetTestClient().PostAsync(new Uri("api/crafts", UriKind.Relative), content, Cancellation);

        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnsupportedMediaType);
        await Handlers(app).Should().BeEqualTo(0);
    }

    [Test]
    [Arguments("one", "1", "\"1\"", "id")]
    [Arguments("1", "one", "\"1\"", "X-Pad")]
    [Arguments("1", "1", "\"one\"", "If-Match")]
    public async Task Should_Answer_400_For_A_Route_Or_Header_Value_It_Cannot_Read(string id, string pad, string tag, string key)
    {
        await using var app = await Start();

        var answer = await Edit(app, Valid, id, pad, tag);

        await IsBadRequest(app, answer);
        await answer.Problem!["errors"]!.AsObject().Select(x => x.Key).Should().BeEquivalentTo([key]);
    }

    [Test]
    [Arguments("api/crafts/1?count=many", "count")]
    [Arguments("api/crafts/one?count=1", "id")]
    public async Task Should_Answer_400_For_A_Query_Or_Route_Value_It_Cannot_Read(string url, string key)
    {
        await using var app = await Start();

        var answer = await Send(app, HttpMethod.Get, url);

        await IsBadRequest(app, answer);
        await answer.Problem!["errors"]!.AsObject().Select(x => x.Key).Should().BeEquivalentTo([key]);
    }

    [Test]
    // DataAnnotations, on the request and on a value within it
    [Arguments("""{"name":"","crew":3}""", "Name")]
    [Arguments("""{"name":"A name that is too long","crew":3}""", "Name")]
    [Arguments("""{"name":"Falcon","crew":3,"engine":{"model":""}}""", "Engine.Model")]
    // a member that is not nullable and isn't there
    [Arguments("""{"crew":3}""", "Name")]
    [Arguments("""{"name":null,"crew":3}""", "Name")]
    // LaunchPad's own
    [Arguments("""{"name":"Falcon","crew":0}""", "Crew")]
    public async Task Should_Answer_422_For_A_Body_That_Breaks_A_Rule(string body, string path)
    {
        await using var app = await Start();

        await IsUnprocessable(app, await Edit(app, body), path);
    }

    [Test]
    [Arguments("""{"name":""}""")]
    [Arguments("{}")]
    public async Task Should_Answer_422_For_A_Rule_Of_A_Function(string body)
    {
        await using var app = await Start();

        await IsUnprocessable(app, await Send(app, HttpMethod.Post, "api/crafts", body), "Name");
    }

    [Test]
    public async Task Should_Answer_422_For_A_Query_Value_That_Breaks_A_Rule()
    {
        await using var app = await Start();

        await IsUnprocessable(app, await Send(app, HttpMethod.Get, "api/crafts/1?count=9"), "Count");
    }

    [Test]
    [Arguments(null)]
    [Arguments("*")]
    public async Task Should_Answer_428_Without_The_Entity_Tag_It_Needs(string? tag)
    {
        await using var app = await Start();

        // The rules are for whoever says which version is meant.
        foreach (var body in (string[])[Valid, """{"name":"","crew":0}"""])
        {
            await ( await Edit(app, body, tag: tag) ).Status.Should().BeEqualTo(HttpStatusCode.PreconditionRequired);
        }

        await Handlers(app).Should().BeEqualTo(0);
    }

    // ASP.NET Core's own answer, rules included: LaunchPad doesn't validate what doesn't go through the mediator.
    [Test]
    [Arguments("{", 0)]
    [Arguments("", 0)]
    [Arguments("""{"name":""}""", 0)]
    [Arguments("""{"name":"A name that is too long"}""", 0)]
    [Arguments("""{"name":"Pad 1"}""", 1)]
    public async Task Should_Leave_A_Hand_Written_Action_To_AspNetCore(string body, int handled)
    {
        await using var app = await Start();

        var answer = await Send(app, HttpMethod.Post, "api/pads", body);

        await answer.Status.Should().BeEqualTo(handled == 0 ? HttpStatusCode.BadRequest : HttpStatusCode.OK);
        await Handlers(app).Should().BeEqualTo(handled);
        if (handled == 0) await answer.Problem!["errors"].Should().NotBeNull();
    }

    [Test]
    [Arguments("/api/crafts", "post")]
    [Arguments("/api/crafts/{id}", "put")]
    [Arguments("/api/crafts/{id}", "get")]
    public async Task Should_State_The_400_In_The_OpenApi_Document(string path, string verb)
    {
        await using var app = await Start();

        var (_, document) = await Send(app, HttpMethod.Get, "openapi/internal.json");

        var content = document!["paths"]![path]![verb]!["responses"]!["400"]!["content"]!["application/problem+json"];
        await content!["schema"].Should().NotBeNull();
    }

    private static async Task IsBadRequest(WebApplication app, (HttpStatusCode Status, JsonObject? Problem) answer)
    {
        await answer.Status.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await answer.Problem!["status"]!.GetValue<int>().Should().BeEqualTo(400);
        await answer.Problem["errors"]!.AsObject().Count.Should().BeGreaterThan(0);
        await Handlers(app).Should().BeEqualTo(0);
    }

    private static async Task IsUnprocessable(WebApplication app, (HttpStatusCode Status, JsonObject? Problem) answer, string path)
    {
        await answer.Status.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await answer.Problem!["errors"]!.ToJsonString().Should().Contain(path);
        await Handlers(app).Should().BeEqualTo(0);
    }

    private static int Handlers(WebApplication app) => app.Services.GetRequiredService<Handled>().Count;

    private static Task<(HttpStatusCode Status, JsonObject? Problem)> Edit(WebApplication app, string body, string id = "1", string pad = "1", string? tag = "\"1\"") =>
        Send(app, HttpMethod.Put, "api/crafts/" + id, body, ("X-Pad", pad), ("If-Match", tag));

    private static async Task<(HttpStatusCode Status, JsonObject? Problem)> Send(WebApplication app, HttpMethod method, string url, string? body = null, params (string Name, string? Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, new Uri(url, UriKind.Relative));
        if (body is { }) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        foreach (var (name, value) in headers)
        {
            if (value is { }) request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await app.GetTestClient().SendAsync(request, Cancellation);
        var json = response.Content.Headers.ContentType?.MediaType?.EndsWith("json", StringComparison.Ordinal) is true ? await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) : null;
        return (response.StatusCode, json);
    }

    private static async Task<WebApplication> Start(Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Critical);
        builder.Services.AddSingleton<Handled>();
        builder.Services.AddJsonTypeInfoResolver(CraftsJsonContext.Default);
        builder.Services.AddControllers().AddApplicationPart(typeof(CraftsController).Assembly);
        configure?.Invoke(builder.Services);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.UseExceptionHandler();
        app.MapControllers();
        app.MapOpenApi();
        await app.StartAsync(Cancellation);
        return app;
    }
}
