using System.Text.Json.Nodes;

using Grpc.Core;
using Grpc.Net.Client;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;

using Validation.Transports.Tests.Protos;

namespace Validation.Transports.Tests;

/// <summary>
///     A client of gRPC, and one of GraphQL, reads what is wrong with its request in one form, whatever the operation answers with and whoever
///     found it. A warning doesn't reject a request: it is among the notices of the answer, of every operation of every transport.
/// </summary>
public class FailureTransportTests
{
    private const string Detail = "One or more validation errors occurred.";

    private const string TooShort = """{"code":"MinLength","message":"Name must be at least 3 characters long","arguments":{"Name":"Name","Min":"3"}}""";
    private const string NotCapital = """{"code":"Matches","message":"Name is not in the expected format","arguments":{"Name":"Name"}}""";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // load answers with the case of its union, track streams and drop has no response.
    [Test]
    [MatrixDataSource]
    public async Task Should_List_The_Failures_The_Same_Way_Over_Grpc([Matrix("code", "proto")] string service, [Matrix("load", "track", "drop")] string operation)
    {
        await using var app = await InvalidRequestTests.Start();

        var exception = await Rejected(app, service, operation, "x");

        await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await exception.Status.Detail.Should().BeEqualTo($"{Detail}\nName: Name must be at least 3 characters long\nName: Name is not in the expected format");
        await exception.Trailers.GetValue("case").Should().BeEqualTo("UnprocessableEntity");
        await Failures(exception).Should().BeEqualTo($$"""[{"path":"Name",{{TooShort[1..]}},{"path":"Name",{{NotCapital[1..]}}]""");
        await Handlers(app).Should().BeEqualTo(0);
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_List_What_A_Handler_Finds_The_Same_Way_Over_Grpc([Matrix("code", "proto")] string service, [Matrix("taken", "malformed")] string name)
    {
        await using var app = await InvalidRequestTests.Start();

        var exception = await Rejected(app, service, "book", name);

        await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await exception.Trailers.GetValue("case").Should().BeEqualTo(name == "malformed" ? "Invalid" : "UnprocessableEntity");
        await Failures(exception)
             .Should()
             .BeEqualTo(
                  name == "malformed"
                      ? """[{"path":"Name","code":"Unknown","message":"There is no such cargo","arguments":{}}]"""
                      : """[{"path":"Name","code":"Taken","message":"The cargo is booked","arguments":{}}]"""
              );
        await exception.Status.Detail.Should().BeEqualTo(name == "malformed" ? "Not a cargo\nName: There is no such cargo" : "Not this cargo\nName: The cargo is booked");
    }

    // Its failures are optional, and it is answered without them too.
    [Test]
    [MatrixDataSource]
    public async Task Should_List_The_Failures_Of_A_Case_Of_The_Application_Over_Grpc([Matrix("code", "proto")] string service, [Matrix("heavy", "odd")] string name)
    {
        await using var app = await InvalidRequestTests.Start();

        var exception = await Rejected(app, service, "book", name);

        await exception.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await exception.Trailers.GetValue("case").Should().BeEqualTo("CargoRejected");
        await Failures(exception)
             .Should()
             .BeEqualTo(name == "heavy" ? """[{"path":"Name","code":"Heavy","message":"The cargo is too heavy","arguments":{}}]""" : null);
    }

    [Test]
    public async Task Should_List_The_Failures_Of_A_Case_Of_The_Application_Over_GraphQL()
    {
        await using var app = await InvalidRequestTests.Start();

        var answer = await Query(app, """bookCargo(request: { name: "heavy" }) { name }""");

        var extensions = answer["errors"]!.AsArray().Single()!["extensions"]!;
        await Text(extensions["case"]).Should().BeEqualTo("\"CargoRejected\"");
        await Text(extensions["errors"]).Should().BeEqualTo("""{"Name":[{"code":"Heavy","message":"The cargo is too heavy","arguments":{}}]}""");
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Send_No_Failures_With_Another_Case_Over_Grpc([Matrix("code", "proto")] string service, [Matrix("missing", "booked")] string name)
    {
        await using var app = await InvalidRequestTests.Start();

        var exception = await Rejected(app, service, "book", name);

        await exception.StatusCode.Should().BeEqualTo(name == "missing" ? StatusCode.NotFound : StatusCode.FailedPrecondition);
        await exception.Status.Detail.Should().BeEqualTo(name == "missing" ? "There is no such cargo" : "Somebody was first");
        await exception.Trailers.GetValue("case").Should().BeEqualTo(name == "missing" ? "NotFound" : "Conflict");
        await exception.Trailers.Any(static z => z.Key == "validation-failures-bin").Should().BeFalse();
    }

    [Test]
    [Arguments("code")]
    [Arguments("proto")]
    public async Task Should_List_The_Failures_The_Same_Way_When_An_Answer_Is_Replayed_Over_Grpc(string service)
    {
        await using var app = await InvalidRequestTests.Start();

        var first = await Rejected(app, service, "book", "taken", key: "one");
        var second = await Rejected(app, service, "book", "taken", key: "one");

        await Handlers(app).Should().BeEqualTo(1);
        await second.Status.Should().BeEqualTo(first.Status);
        await second.Trailers.GetValue("case").Should().BeEqualTo("UnprocessableEntity");
        await Failures(second).Should().BeEqualTo(Failures(first));
    }

    [Test]
    [Arguments("loadCargo(request: { name: \"x\", crew: 1 }) { name }")]
    [Arguments("dropCargo(request: { name: \"x\", crew: 1 })")]
    public async Task Should_List_The_Failures_The_Same_Way_Over_GraphQL(string field)
    {
        await using var app = await InvalidRequestTests.Start();

        var error = ( await Query(app, field) )["errors"]!.AsArray().Single()!;

        await error["message"]!.GetValue<string>().Should().BeEqualTo(Detail);
        await error["extensions"]!
             .ToJsonString()
             .Should()
             .BeEqualTo(JsonNode.Parse($$$"""{"code":"BAD_USER_INPUT","case":"UnprocessableEntity","errors":{"Name":[{{{TooShort}}},{{{NotCapital}}}]}}""")!.ToJsonString());
        await Handlers(app).Should().BeEqualTo(0);
    }

    [Test]
    [Arguments("taken", "BAD_USER_INPUT", "UnprocessableEntity", """{"Name":[{"code":"Taken","message":"The cargo is booked","arguments":{}}]}""")]
    [Arguments("malformed", "BAD_USER_INPUT", "Invalid", """{"Name":[{"code":"Unknown","message":"There is no such cargo","arguments":{}}]}""")]
    [Arguments("missing", "NOT_FOUND", "NotFound", null)]
    [Arguments("booked", "CONFLICT", "Conflict", null)]
    public async Task Should_List_What_A_Handler_Finds_The_Same_Way_Over_GraphQL(string name, string code, string @case, string? errors)
    {
        await using var app = await InvalidRequestTests.Start();

        // The second one is replayed.
        foreach (var _ in new[] { 1, 2 })
        {
            var extensions = ( await Query(app, $$"""bookCargo(request: { name: "{{name}}", key: "one" }) { name }""") )["errors"]!.AsArray().Single()!["extensions"]!;
            await extensions["code"]!.GetValue<string>().Should().BeEqualTo(code);
            await extensions["case"]!.GetValue<string>().Should().BeEqualTo(@case);
            await Text(extensions["errors"]).Should().BeEqualTo(errors);
        }

        await Handlers(app).Should().BeEqualTo(1);
    }

    // Twice the same request but for its name, which is accepted once and rejected once: the warning is there both times, one time each.
    // GraphQL has no streams.
    [Test]
    [MatrixDataSource]
    [MatrixExclusion("graphql", "track", "Falcon")]
    [MatrixExclusion("graphql", "track", "x")]
    public async Task Should_Send_The_Warnings_As_Notices(
        [Matrix("minimal", "controller", "code", "proto", "graphql")] string host,
        [Matrix("load", "track", "drop")] string operation,
        [Matrix("Falcon", "x")] string name
    )
    {
        await using var app = await InvalidRequestTests.Start();

        var (notices, failures) = host switch
        {
            "graphql" => await OfGraphQL(),
            "code" or "proto" => await OfGrpc(),
            _ => await OfHttp(),
        };

        await notices
             .Should()
             .BeEqualTo(
                  """[{"path":"Crew","code":"LessThanOrEqualTo","message":"Crew must be less than or equal to 7","severity":"Warning","arguments":{"Name":"Crew","Other":"7"}}]"""
              );
        // nor is it among the failures
        await ( failures is null ).Should().BeEqualTo(name == "Falcon");
        await ( failures ?? "" ).Should().NotContain("Crew");
        await Handlers(app).Should().BeEqualTo(name == "Falcon" ? 1 : 0);

        async Task<(string? Notices, string? Failures)> OfHttp()
        {
            using var response = await app.GetTestClient().PostAsJsonAsync(new Uri($"api/{host}-cargo/{operation}", UriKind.Relative), new { name, crew = 9 }, Cancellation);
            return (
                response.Headers.TryGetValues("Validation-Notices", out var values) ? Text(JsonNode.Parse(values.Single())) : null,
                response.IsSuccessStatusCode ? null : await response.Content.ReadAsStringAsync(Cancellation)
            );
        }

        async Task<(string? Notices, string? Failures)> OfGrpc()
        {
            var (trailers, exception) = await Call(app, host, operation, name, crew: 9);
            return (trailers.GetValueBytes("validation-notices-bin") is { } bytes ? Text(JsonNode.Parse(bytes)) : null, exception is null ? null : Failures(exception));
        }

        async Task<(string? Notices, string? Failures)> OfGraphQL()
        {
            var answer = await Query(app, $$"""{{operation}}Cargo(request: { name: "{{name}}", crew: 9 }) {{( operation == "load" ? "{ name }" : "" )}}""");
            return (Text(answer["extensions"]?["validationNotices"]), answer["errors"]?.ToJsonString());
        }
    }

    private static string? Text(JsonNode? node) => node?.ToJsonString();

    private static string? Failures(RpcException exception) =>
        exception.Trailers.GetValueBytes("validation-failures-bin") is { } failures ? Text(JsonNode.Parse(failures)) : null;

    private static int Handlers(WebApplication app) => app.Services.GetRequiredService<Handled>().Count;

    private static async Task<JsonObject> Query(WebApplication app, string field)
    {
        using var response = await app.GetTestClient().PostAsJsonAsync(new Uri("graphql", UriKind.Relative), new { query = $"mutation {{ {field} }}" }, Cancellation);
        return ( await response.Content.ReadFromJsonAsync<JsonObject>(Cancellation) )!;
    }

    private static async Task<RpcException> Rejected(WebApplication app, string service, string operation, string name, string? key = null) =>
        ( await Call(app, service, operation, name, 1, key) ).Exception ?? throw new InvalidOperationException("The call succeeded.");

    // The trailers of the call, which those of an exception are among.
    private static async Task<(Metadata Trailers, RpcException? Exception)> Call(WebApplication app, string service, string operation, string name, int crew, string? key = null)
    {
        using var channel = GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new() { HttpHandler = app.GetTestServer().CreateHandler() });
        try
        {
            return (service == "code" ? await CodeFirst() : await ProtoFirst(), null);
        }
        catch (RpcException exception)
        {
            return (exception.Trailers, exception);
        }

        async Task<Metadata> CodeFirst()
        {
            var client = channel.CreateGrpcService<ICargoServiceContract>();
            var context = new CallContext(new CallOptions(cancellationToken: Cancellation), CallContextFlags.CaptureMetadata);
            switch (operation)
            {
                case "load":
                    await client.LoadCargo(new(name, crew), context);
                    break;
                case "book":
                    await client.BookCargo(new(name, key), context);
                    break;
                case "track":
                    await foreach (var _ in client.TrackCargo(new(name, crew), context)) { }

                    break;
                default:
                    await client.DropCargo(new(name, crew), context);
                    break;
            }

            return context.ResponseTrailers();
        }

        async Task<Metadata> ProtoFirst()
        {
            var client = new Cargo.CargoClient(channel);
            switch (operation)
            {
                case "load":
                    return await Trailers(client.LoadCargoAsync(new() { Name = name, Crew = crew }, cancellationToken: Cancellation));
                case "book":
                    return await Trailers(client.BookCargoAsync(new() { Name = name, Key = key ?? "" }, cancellationToken: Cancellation));
                case "drop":
                    return await Trailers(client.DropCargoAsync(new() { Name = name, Crew = crew }, cancellationToken: Cancellation));
                default:
                    using (var call = client.TrackCargo(new() { Name = name, Crew = crew }, cancellationToken: Cancellation))
                    {
                        while (await call.ResponseStream.MoveNext(Cancellation)) { }

                        return call.GetTrailers();
                    }
            }
        }

        static async Task<Metadata> Trailers<T>(AsyncUnaryCall<T> call)
        {
            using (call)
            {
                await call;
                return call.GetTrailers();
            }
        }
    }
}
