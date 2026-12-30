using System.Net;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.TestHost;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;

using NotFound = Microsoft.AspNetCore.Http.HttpResults.NotFound;

namespace OpenApi.Tests;

/// <summary>
///     The OpenAPI document of an application with a hand-written endpoint that answers with a type no JSON context declares. What the endpoint
///     itself does is in <c>EndpointJsonMetadataTests</c> of <c>foundation/test/AspNetCore.Tests</c>.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public class EndpointDocumentTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static IEnumerable<Func<(string Case, Delegate Handler)>> Failing()
    {
        yield return () => ("Ok", () => TypedResults.Ok(new Status("ok")));
        yield return () => ("Task of Ok", () => Task.FromResult(TypedResults.Ok(new Status("ok"))));
        yield return () => ("Results", Results<Ok<Status>, NotFound> () => TypedResults.Ok(new Status("ok")));
        yield return () => ("server-sent events", () => TypedResults.ServerSentEvents(AsyncEnumerable.Repeat(new Status("ok"), 1)));
    }

    // The other endpoints work, as a typed result writes itself.
    [Test]
    [MethodDataSource(nameof(Failing))]
    public async Task Should_Fail_For_The_Type_Of_A_Typed_Result(string @case, Delegate handler)
    {
        await using var app = await Start(handler);

        await ( await Failure(app) ).Should().Contain($"'{typeof(Status)}'").Because(@case);
    }

    // ASP.NET Core writes what the filter returns, so only the document needs the type.
    [Test]
    public async Task Should_Fail_For_The_Type_A_Filter_Replaces()
    {
        await using var app = await Start(() => new Status("ok"), endpoint => endpoint.AddEndpointFilter(async (context, next) => ( (Status)( await next(context) )! ).State));
        using var client = app.GetTestClient();

        using var response = await client.PostAsync(new Uri("/endpoint", UriKind.Relative), null, Cancellation);
        await ( await response.Content.ReadAsStringAsync(Cancellation) ).Should().BeEqualTo("ok");
        await ( await Failure(app) ).Should().Contain($"'{typeof(Status)}'");
    }

    public static IEnumerable<Func<(string Case, Delegate Handler)>> Streams()
    {
        yield return () => ("Stream", Stream () => new MemoryStream([1, 2, 3]));
        yield return () => ("MemoryStream", () => new MemoryStream([1, 2, 3]));
        yield return () => ("PipeReader", () => System.IO.Pipelines.PipeReader.Create(new MemoryStream([1, 2, 3])));
        yield return () => ("Ok of a Stream", () => TypedResults.Ok<Stream>(new MemoryStream([1, 2, 3])));
    }

    // LaunchPad describes a stream, though the endpoint fails: ASP.NET Core writes what a handler returns as JSON.
    [Test]
    [MethodDataSource(nameof(Streams))]
    public async Task Should_Describe_A_Returned_Stream(string @case, Delegate handler)
    {
        await using var app = await Start(handler);
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation) ).Should().Contain("/endpoint").Because(@case);
    }

    private static async Task<WebApplication> Start(Delegate handler, Action<RouteHandlerBuilder>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(EndpointDocumentTests).Assembly.GetName().Name }
        );
        builder.WebHost.UseTestServer();
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapOpenApi();
        app.MapGet("/other", () => "other");
        var endpoint = app.MapPost("/endpoint", handler);
        configure?.Invoke(endpoint);
        await app.StartAsync(Cancellation);
        return app;
    }

    // The exception the developer exception page describes in a 500, while the application's other endpoint still answers.
    private static async Task<string> Failure(WebApplication app)
    {
        using var client = app.GetTestClient();
        await ( await client.GetStringAsync(new Uri("/other", UriKind.Relative), Cancellation) ).Should().BeEqualTo("other");
        using var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation);
        var body = await response.Content.ReadAsStringAsync(Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError).Because(body);
        return JsonNode.Parse(body)!["detail"]!.ToString();
    }

    public sealed record Status(string State);
}
