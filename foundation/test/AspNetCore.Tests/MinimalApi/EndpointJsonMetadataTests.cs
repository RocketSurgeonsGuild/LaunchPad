using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Foundation;

using NotFound = Microsoft.AspNetCore.Http.HttpResults.NotFound;

namespace AspNetCore.Tests.MinimalApi;

/// <summary>
///     What happens in an application wired by its joints when a hand-written endpoint reads or writes a type no JSON context declares. LPAD1030
///     reports exactly these types: <c>EndpointJsonMetadataTests</c> in <c>foundation/test/Generators.Json.Tests</c> has the same cases.
/// </summary>
[NotInParallel(nameof(SystemJsonTextJoint.KeepReflectionSwitch))]
public partial class EndpointJsonMetadataTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // ASP.NET Core asks for the metadata of these when it builds the endpoint, and it builds all of them together.
    public static IEnumerable<Func<(string Case, Delegate Handler, Type Missing)>> Breaking()
    {
        yield return () => ("returned", () => new Status("ok"), typeof(Status));
        yield return () => ("Task", () => Task.FromResult(new Status("ok")), typeof(Status));
        yield return () => ("ValueTask", () => ValueTask.FromResult(new Status("ok")), typeof(Status));
        yield return () => ("nullable reference", Status? () => null, typeof(Status));
        yield return () => ("nullable value", Reading? () => null, typeof(Reading?));
        yield return () => ("nullable of a declared value", KnownReading? () => null, typeof(KnownReading?));
        yield return () => ("nullable framework value", bool? () => null, typeof(bool?));
        yield return () => ("stream of items", IAsyncEnumerable<Status> () => AsyncEnumerable.Empty<Status>(), typeof(IAsyncEnumerable<Status>));
        yield return () => ("stream of declared items", IAsyncEnumerable<Known> () => AsyncEnumerable.Empty<Known>(), typeof(IAsyncEnumerable<Known>));
        yield return () => ("array of a declared type", () => new[] { new Known("ok") }, typeof(Known[]));
        yield return () => ("list of a declared type", () => new List<Known>(), typeof(List<Known>));
        yield return () => ("bytes", () => Array.Empty<byte>(), typeof(byte[]));
        yield return () => ("enum", () => Kind.Sunny, typeof(Kind));
        yield return () => ("union", Pet () => new Cat("Tom"), typeof(Pet));
        yield return () => ("inferred body", (Status status) => "ok", typeof(Status));
        yield return () => ("[FromBody]", ([FromBody] Status status) => "ok", typeof(Status));
        yield return () => ("[FromBody] sequence", ([FromBody] IEnumerable<Status> statuses) => "ok", typeof(IEnumerable<Status>));
        yield return () => ("nullable body", (Reading? reading) => "ok", typeof(Reading?));
        yield return () => ("[AsParameters]", ([AsParameters] Input input) => "ok", typeof(Status));
    }

    [Test]
    [MethodDataSource(nameof(Breaking))]
    public async Task Should_Stop_Every_Endpoint(string @case, Delegate handler, Type missing)
    {
        await using var app = await Start(handler);

        await ( await Failure(app, HttpMethod.Get, "/other") ).Should().Contain($"JsonTypeInfo metadata for type '{missing}' was not provided").Because(@case);
        await ( await Failure(app, HttpMethod.Post, "/endpoint") ).Should().Contain($"'{missing}'").Because(@case);
    }

    // A typed result writes itself: only its own endpoint fails, and the OpenAPI document that describes it.
    public static IEnumerable<Func<(string Case, Delegate Handler)>> Failing()
    {
        yield return () => ("Ok", () => TypedResults.Ok(new Status("ok")));
        yield return () => ("Task of Ok", () => Task.FromResult(TypedResults.Ok(new Status("ok"))));
        yield return () => ("Results", Results<Ok<Status>, NotFound> () => TypedResults.Ok(new Status("ok")));
        yield return () => ("server-sent events", () => TypedResults.ServerSentEvents(AsyncEnumerable.Repeat(new Status("ok"), 1)));
    }

    [Test]
    [MethodDataSource(nameof(Failing))]
    public async Task Should_Only_Stop_An_Endpoint_With_A_Typed_Result(string @case, Delegate handler)
    {
        await using var app = await Start(handler);
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/other", UriKind.Relative), Cancellation) ).Should().BeEqualTo("other");
        await ( await Fails(app, HttpMethod.Post, "/endpoint") ).Should().BeTrue().Because(@case);
        await ( await Failure(app, HttpMethod.Get, "/openapi/v1.json") ).Should().Contain($"'{typeof(Status)}'").Because(@case);
    }

    public static IEnumerable<Func<(string Case, Delegate Handler)>> Working()
    {
        yield return () => ("string", () => "ok");
        yield return () => ("nothing", () => { });
        yield return () => ("Task", () => Task.CompletedTask);
        yield return () => ("ValueTask", () => ValueTask.CompletedTask);
        yield return () => ("int", () => 1);
        yield return () => ("list of strings", () => new List<string>());
        yield return () => ("IResult", IResult () => TypedResults.Ok());
        yield return () => ("Ok of a string", () => TypedResults.Ok("ok"));
        yield return () => ("JSON with its own metadata", () => TypedResults.Json(new Status("ok"), OtherContext.Default.Status));
        yield return () => ("events of strings", () => TypedResults.ServerSentEvents(AsyncEnumerable.Repeat("ok", 1)));
        yield return () => ("file", () => TypedResults.File([1, 2, 3], "image/png"));
        yield return () => ("stream", () => TypedResults.Stream(new MemoryStream([1, 2, 3]), "image/png"));
        yield return () => ("problem details", () => new ProblemDetails());
        yield return () => ("declared", () => new Known("ok"));
        // What a declared type reaches
        yield return () => ("declared union", KnownPet () => new KnownCat("Tom"));
        yield return () => ("case of a declared union", () => new KnownCat("Tom"));
        yield return () => ("derived type a declared one names", () => new KnownCircle(1));
        yield return () => ("item of a declared collection", () => new KnownItem(1));
        yield return () => ("included property of a declared type", () => new KnownPart(1));
        yield return () => ("property of a base interface", () => new KnownBasePart(1));
        yield return () => ("parameter of a declared type's constructor", IEnumerable<KnownLine> () => []);
        yield return () => ("errors of problem details", IDictionary<string, string[]> () => new Dictionary<string, string[]>());
        // Not the body
        yield return () => ("service", (Counter counter) => "ok");
        yield return () => ("sequence of services", (IEnumerable<Counter> counters) => "ok");
        yield return () => ("query", (Kind? kind, int? page) => "ok");
        yield return () => ("header", ([FromHeader(Name = "X-Kind")] string? kind) => "ok");
        yield return () => ("TryParse", (Parsed? parsed) => "ok");
        yield return () => ("BindAsync", (Bound? bound) => "ok");
        yield return () => ("special types", (HttpContext context, HttpRequest request, Stream body, CancellationToken token) => "ok");
        yield return () => ("[FromBody] stream", ([FromBody] Stream body) => "ok");
    }

    [Test]
    [MethodDataSource(nameof(Working))]
    public async Task Should_Answer(string @case, Delegate handler)
    {
        await using var app = await Start(handler);
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/other", UriKind.Relative), Cancellation) ).Should().BeEqualTo("other").Because(@case);
        using var response = await client.PostAsync(new Uri("/endpoint", UriKind.Relative), new StringContent("{}", Encoding.UTF8, "application/json"), Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK).Because(@case);
    }

    // ASP.NET Core writes what the filter returns, so only the document needs the type.
    [Test]
    public async Task Should_Only_Stop_The_Document_Of_An_Endpoint_With_A_Filter()
    {
        await using var app = await Start(() => new Status("ok"), endpoint => endpoint.AddEndpointFilter(async (context, next) => ( (Status)( await next(context) )! ).State));
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/other", UriKind.Relative), Cancellation) ).Should().BeEqualTo("other");
        using var response = await client.PostAsync(new Uri("/endpoint", UriKind.Relative), null, Cancellation);
        await ( await response.Content.ReadAsStringAsync(Cancellation) ).Should().BeEqualTo("ok");
        await ( await Failure(app, HttpMethod.Get, "/openapi/v1.json") ).Should().Contain($"'{typeof(Status)}'");
    }

    // LaunchPad describes a stream in the OpenAPI documents, but ASP.NET Core writes what a handler returns as JSON, which a stream can't be.
    public static IEnumerable<Func<(string Case, Delegate Handler)>> Streams()
    {
        yield return () => ("Stream", Stream () => new MemoryStream([1, 2, 3]));
        yield return () => ("MemoryStream", () => new MemoryStream([1, 2, 3]));
        yield return () => ("PipeReader", () => System.IO.Pipelines.PipeReader.Create(new MemoryStream([1, 2, 3])));
        yield return () => ("Ok of a Stream", () => TypedResults.Ok<Stream>(new MemoryStream([1, 2, 3])));
    }

    [Test]
    [MethodDataSource(nameof(Streams))]
    public async Task Should_Not_Write_A_Returned_Stream(string @case, Delegate handler)
    {
        await using var app = await Start(handler);
        using var client = app.GetTestClient();

        await ( await client.GetStringAsync(new Uri("/other", UriKind.Relative), Cancellation) ).Should().BeEqualTo("other").Because(@case);
        await ( await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation) ).Should().Contain("/endpoint").Because(@case);
        await ( await Failure(app, HttpMethod.Post, "/endpoint") ).Should().Contain("TypedResults.Stream").Because(@case);
    }

    private static async Task<WebApplication> Start(Delegate handler, Action<RouteHandlerBuilder>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = "Development", ApplicationName = typeof(EndpointJsonMetadataTests).Assembly.GetName().Name }
        );
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<Counter>();
        builder.Services.AddOpenApi();
        builder.Services.AddJsonTypeInfoResolver(KnownContext.Default);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapOpenApi();
        app.MapGet("/other", () => "other");
        var endpoint = app.MapPost("/endpoint", handler);
        configure?.Invoke(endpoint);
        await app.StartAsync(Cancellation);
        return app;
    }

    // The exception the developer exception page describes in a 500.
    private static async Task<string> Failure(WebApplication app, HttpMethod method, string path)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        using var response = await client.SendAsync(request, Cancellation);
        var body = await response.Content.ReadAsStringAsync(Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.InternalServerError).Because(body);
        return JsonNode.Parse(body)!["detail"]!.ToString();
    }

    // Server-sent events have begun the response when they fail, so there is no 500 left to answer.
    private static async Task<bool> Fails(WebApplication app, HttpMethod method, string path)
    {
        using var client = app.GetTestClient();
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        try
        {
            using var response = await client.SendAsync(request, Cancellation);
            return response.StatusCode == HttpStatusCode.InternalServerError;
        }
        catch (Exception exception) when (exception is NotSupportedException or HttpRequestException or IOException)
        {
            return true;
        }
    }

    public sealed record Status(string State);
    public readonly record struct Reading(int Value);
    public enum Kind { Sunny, Rainy }
    public sealed record Cat(string Name);
    public sealed record Dog(string Name);
    public readonly union Pet(Cat, Dog);
    public sealed record Input([FromQuery] int? Page, [FromBody] Status Body);

    public sealed record Known(string State);
    public readonly record struct KnownReading(int Value);
    public sealed record KnownCat(string Name);
    public readonly union KnownPet(KnownCat, int);
    [JsonDerivedType(typeof(KnownCircle), "circle")] public record KnownShape;
    public sealed record KnownCircle(int Radius) : KnownShape;
    public sealed record KnownItem(int Id);
    public sealed class KnownItems : List<KnownItem>;
    public sealed record KnownPart(int Id);
    public sealed class KnownWhole { [JsonInclude] internal KnownPart? Part { get; set; } }
    public sealed record KnownBasePart(int Id);
    public interface IKnownBase { KnownBasePart Part { get; } }
    public interface IKnownDerived : IKnownBase;
    public sealed record KnownLine(int Id);
    public sealed class KnownOrder(IEnumerable<KnownLine> lines) { public IReadOnlyList<KnownLine> Lines { get; } = [.. lines]; }

    public sealed class Counter
    {
        public int Count { get; set; }
    }

    public sealed record Parsed(int Value)
    {
        public static bool TryParse(string? text, out Parsed? value) => ( value = int.TryParse(text, out var number) ? new(number) : null ) is { };
    }

    public sealed record Bound(string Path)
    {
        public static ValueTask<Bound?> BindAsync(HttpContext context) => new(new Bound(context.Request.Path));
    }

    [JsonSerializable(typeof(Known))]
    [JsonSerializable(typeof(KnownReading))]
    [JsonSerializable(typeof(KnownPet))]
    [JsonSerializable(typeof(KnownShape))]
    [JsonSerializable(typeof(KnownItems))]
    [JsonSerializable(typeof(KnownWhole))]
    [JsonSerializable(typeof(IKnownDerived))]
    [JsonSerializable(typeof(KnownOrder))]
    private sealed partial class KnownContext : JsonSerializerContext;

    // Not registered: only a result that is given its metadata uses it.
    [JsonSerializable(typeof(Status))]
    private sealed partial class OtherContext : JsonSerializerContext;
}
