extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Google.Protobuf;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using ProtoFirst = keryxserver::Api.Functional.Keryx.Server.ProtoFirst;
using Server = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     The members of a request that the server fills, on a running server of each transport: a handler has the default of an
///     <c>[ApiIgnore]</c> member and the application's service in an <c>[ApiService]</c> one, whether the call carries a value for it or not.
/// </summary>
public class SeatTests
{
    private const string Filled = $"Ada economy 1 False {Server.SeatsApp.Site}";
    private const string Json = """{"name":"Ada","cabin":"cockpit","bags":9,"isCrew":true,"site":{"name":"sent"}}""";
    private const string Input = """{ name: "Ada", cabin: "cockpit", bags: 9, isCrew: true, site: { name: "sent" } }""";
    private const string Query = "name=Ada&cabin=cockpit&bags=9&isCrew=true&site=sent";

    // What each call sends for the operation of a transport. A field of a message has the same number whether the .proto or the code is first.
    private static readonly byte[] Message = new ProtoFirst.BookSeatRequest { Name = "Ada", Cabin = "cockpit", Bags = 9, IsCrew = true, Site = new() { Name = "sent" } }.ToByteArray();

    public static IEnumerable<(GuardedTransport Transport, string Operation)> Calls() =>
        from transport in Enum.GetValues<GuardedTransport>()
        from operation in (string[])["Book", "Change", "Find", "Cancel"]
        // A GraphQL host has mutations only, and ZeroAlloc.Mapping makes no request with a required member.
        where (transport, operation) is not ( (GuardedTransport.GraphQL, "Find") or (GuardedTransport.ProtoFirstGrpc, "Cancel") )
        select (transport, operation);

    [Test]
    [MethodDataSource(nameof(Calls))]
    public async Task Should_Fill_The_Members_Of_The_Server(GuardedTransport transport, string operation, CancellationToken cancellationToken)
    {
        await using var server = await Server.SeatsApp.StartAsync(transport);

        await ( await Send(server, transport, operation, cancellationToken) ).Should().BeEqualTo(Filled);
    }

    // The requests are in the project of their hosts, and one of the members hides that of a base class.
    [Test]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.GraphQL)]
    public async Task Should_Fill_The_Members_InheritFrom_Writes(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await WrittenSeatsApp.StartAsync(transport.ToString());

        await ( await Send(server, transport, "Copy", cancellationToken) ).Should().BeEqualTo(Filled);
    }

    [Test]
    public async Task Should_Leave_The_Members_Of_The_Server_Out_Of_The_Changes_A_Request_Tracks(CancellationToken cancellationToken)
    {
        await using var server = await WrittenSeatsApp.StartAsync("Controller");

        await ( await Send(server, GuardedTransport.Controller, "Track", cancellationToken) ).Should().BeEqualTo("Ada first 2 False stored");
    }

    // The members a patch doesn't change are those the handler loaded, and the service is no part of either call.
    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.GraphQL)]
    public async Task Should_Leave_The_Members_Of_The_Server_Out_Of_A_Patch(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.SeatsApp.StartAsync(transport);

        await ( await Send(server, transport, "Patch", cancellationToken) ).Should().BeEqualTo("Ada first 2 False stored");
    }

    private static async Task<string> Send(WebApplication server, GuardedTransport transport, string operation, CancellationToken cancellationToken)
    {
        using var request = transport switch
        {
            GuardedTransport.MinimalApi or GuardedTransport.Controller => Http(operation),
            GuardedTransport.GraphQL => new(HttpMethod.Post, "/graphql")
            {
                Content = Text(JsonSerializer.Serialize(new Dictionary<string, string> { ["query"] = $"mutation {{ {operation.ToLowerInvariant()}Seat(request: {Input}) {{ values }} }}" })),
            },
            GuardedTransport.Grpc or GuardedTransport.ProtoFirstGrpc => Grpc(Paths(server).Single(path => path.EndsWith($"/{operation}Seat", StringComparison.Ordinal))),
            _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null),
        };

        using var response = await server.GetTestClient().SendAsync(request, cancellationToken);
        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK).Because(Encoding.UTF8.GetString(content));
        if (transport is GuardedTransport.Grpc or GuardedTransport.ProtoFirstGrpc)
        {
            await content.Length.Should().BeGreaterThan(5).Because($"{response.Headers} {response.TrailingHeaders}");
            return ProtoFirst.SeatReply.Parser.ParseFrom(content, 5, content.Length - 5).Values;
        }

        using var json = JsonDocument.Parse(content);
        var answer = transport is GuardedTransport.GraphQL
            ? json.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object ? data.EnumerateObject().Single().Value : throw new InvalidOperationException(json.RootElement.ToString())
            : json.RootElement;
        return answer.GetProperty("values").GetString()!;
    }

    private static HttpRequestMessage Http(string operation) => operation switch
    {
        "Book" => new(HttpMethod.Post, "/api/seats/book") { Content = Text(Json) },
        "Copy" => new(HttpMethod.Post, "/api/seats/copy") { Content = Text(Json) },
        "Track" => new(HttpMethod.Post, "/api/seats/track") { Content = Text(Json) },
        "Change" => new(HttpMethod.Put, "/api/seats/change") { Content = Text(Json) },
        "Patch" => new(HttpMethod.Patch, "/api/seats/patch") { Content = Text(Json) },
        // The values are in a body too, which the operation doesn't read.
        "Find" => new(HttpMethod.Get, "/api/seats/find?" + Query) { Content = Text(Json) },
        "Cancel" => new(HttpMethod.Delete, "/api/seats/cancel?" + Query) { Content = Text(Json) },
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
    };

    private static HttpRequestMessage Grpc(string path)
    {
        // The message with its five bytes in front, the last of which is its length.
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Version = HttpVersion.Version20, Content = new ByteArrayContent([0, 0, 0, 0, (byte)Message.Length, .. Message]) };
        request.Content.Headers.ContentType = new("application/grpc");
        request.Headers.TE.Add(new("trailers"));
        return request;
    }

    private static IEnumerable<string> Paths(IEndpointRouteBuilder server) =>
        server.DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText!).Distinct();

    private static StringContent Text(string json) => new(json, Encoding.UTF8, "application/json");
}
