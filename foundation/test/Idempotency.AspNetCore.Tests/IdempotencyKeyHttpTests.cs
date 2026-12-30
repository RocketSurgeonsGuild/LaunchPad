using System.Net;
using System.Text.Json;
using Idempotency.Tests;
using Joinery.Dovetail;
using Joinery.Dovetail.Joints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.AspNetCore.Tests;

/// <summary>
///     The <c>Idempotency-Key</c> header over HTTP: the generated Minimal API endpoints and controllers bind it to the request's
///     <c>[IdempotencyKey]</c> member, and the OpenAPI document lists it.
/// </summary>
public class IdempotencyKeyHttpTests
{
    private static async Task<WebApplication> Start(bool controllers)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        var context = await DovetailContext.FromAsync(Imports.Joints());
        await builder.Configuration.ApplyConfiguration(context);
        context.Set<IConfiguration>(builder.Configuration);
        await builder.Services.ApplyService(context);
        builder.Services.AddSingleton<Handled>();
        builder.Services.AddJsonTypeInfoResolver(IdempotencyJsonContext.Default);
        builder.Services.ConfigureHttpJsonOptions(
            options =>
            {
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, IdempotencyJsonContext.Default);
                options.SerializerOptions.TypeInfoResolverChain.Insert(1, HttpJsonContext.Default);
            }
        );
        builder.Services.AddOpenApi("internal");
        if (controllers) builder.Services.AddControllers().AddApplicationPart(typeof(IdempotencyKeyHttpTests).Assembly);

        var app = builder.Build();
        app.MapOpenApi();
        if (controllers) app.MapControllers();
        else app.MapLaunchesEndpoints();
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpResponseMessage> Launch(HttpClient http, string rocket, string? key, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/launches") { Content = JsonContent.Create(new { rocket }) };
        if (key is { }) request.Headers.Add("Idempotency-Key", key);
        return await http.SendAsync(request, cancellationToken);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Replay_The_Answer_To_A_Request_Sent_Again_With_Its_Idempotency_Key(bool controllers, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        using var first = await Launch(http, "Falcon", "launch-1", cancellationToken);
        using var second = await Launch(http, "Falcon", "launch-1", cancellationToken);

        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await second.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await second.Content.ReadAsStringAsync(cancellationToken) ).Should().BeEqualTo(await first.Content.ReadAsStringAsync(cancellationToken));
        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    // The one a handler answers is stored and read again, so its failures have to come back as they were.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_List_The_Failures_In_One_Form_When_An_Answer_Is_Replayed(bool controllers, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        using var first = await Launch(http, "booked", "launch-2", cancellationToken);
        using var replayed = await Launch(http, "booked", "launch-2", cancellationToken);

        const string Failures = """{"Rocket":[{"code":"Booked","message":"The rocket is booked","arguments":{"Until":"Friday"}}]}""";
        await ( await Errors(first, cancellationToken) ).Should().BeEqualTo(Failures);
        await ( await Errors(replayed, cancellationToken) ).Should().BeEqualTo(Failures);
        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(1);
    }

    // Nothing is wrong with a member there, so the object of the failures is empty.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Answer_A_Reused_Key_In_The_Form_Of_Every_422(bool controllers, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        using var first = await Launch(http, "Falcon", "launch-3", cancellationToken);
        using var reused = await Launch(http, "Starship", "launch-3", cancellationToken);

        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Errors(reused, cancellationToken) ).Should().BeEqualTo("{}");
    }

    private static async Task<string> Errors(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        return ( await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken) ).GetProperty("errors").GetRawText();
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Refuse_A_Key_That_Is_Too_Long_Or_Has_A_Control_Character([Matrix] bool controllers, [Matrix] bool isLong, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        using var refused = await Launch(http, "Falcon", isLong ? new('k', 256) : "launch\t4", cancellationToken);

        await refused.StatusCode.Should().BeEqualTo(HttpStatusCode.UnprocessableEntity);
        await ( await refused.Content.ReadAsStringAsync(cancellationToken) ).Should().Contain(isLong ? "255 characters" : "control character");
        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Run_Every_Request_Sent_Without_An_Idempotency_Key(bool controllers, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        using var first = await Launch(http, "Falcon", null, cancellationToken);
        using var second = await Launch(http, "Falcon", null, cancellationToken);

        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_List_The_Idempotency_Key_Header_In_The_OpenApi_Document(bool controllers, CancellationToken cancellationToken)
    {
        await using var app = await Start(controllers);
        using var http = app.GetTestClient();

        var document = await http.GetFromJsonAsync<JsonElement>("openapi/internal.json", cancellationToken);
        var operation = document.GetProperty("paths").GetProperty("/api/launches").GetProperty("post");
        var header = operation.GetProperty("parameters").EnumerateArray().Single(p => p.GetProperty("name").GetString() == "Idempotency-Key");

        await header.GetProperty("in").GetString().Should().BeEqualTo("header");
    }
}

/// <summary>What the controllers' OpenAPI document describes besides the requests and responses: MVC's 400.</summary>
[System.Text.Json.Serialization.JsonSerializable(typeof(Microsoft.AspNetCore.Mvc.ValidationProblemDetails))]
internal sealed partial class HttpJsonContext : System.Text.Json.Serialization.JsonSerializerContext;

[Operation<LaunchRocket.Request>(Route = "", Verb = "POST")]
public static partial class LaunchesEndpoints;

[Operation<LaunchRocket.Request>(Route = "", Verb = "POST")]
public partial class LaunchesController;
