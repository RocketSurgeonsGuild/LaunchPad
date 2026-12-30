extern alias keryxserver;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Server = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>
///     From where, how often and with which token a running server of each transport can be called: by the attributes on the class of a
///     controller or a gRPC service, and by what LPAD1058 says to do instead wherever such an attribute has no effect.
/// </summary>
public class LimitTests
{
    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.ProtoFirstGrpc)]
    [Arguments(GuardedTransport.GraphQL)]
    public async Task Should_Have_The_Policies_Of_Its_Host(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.LimitedApp.StartAsync(transport, GuardedLimit.Policies);
        var store = server.Services.GetRequiredService<RocketStore>();

        using var first = await Create(server, transport, cancellationToken);
        await first.IsSuccessStatusCode.Should().BeTrue();
        await Origin(first).Should().BeEqualTo(Server.LimitedApp.Partner);
        await store.Uses.Should().BeEqualTo(1);

        using var second = await Create(server, transport, cancellationToken);
        await second.StatusCode.Should().BeEqualTo(HttpStatusCode.TooManyRequests);
        await store.Uses.Should().BeEqualTo(1);
    }

    // The application has a CORS policy for every endpoint, and lets one request in altogether.
    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.ProtoFirstGrpc)]
    [Arguments(GuardedTransport.GraphQL)]
    public async Task Should_Turn_Off_The_Policies_Of_The_Application(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.LimitedApp.StartAsync(transport, GuardedLimit.None);

        for (var call = 1; call <= 3; call++)
        {
            using var response = await Create(server, transport, cancellationToken);
            await response.IsSuccessStatusCode.Should().BeTrue();
            await Origin(response).Should().BeNull();
            await server.Services.GetRequiredService<RocketStore>().Uses.Should().BeEqualTo(call);
        }
    }

    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.GraphQL)]
    public async Task Should_Ask_For_A_Token(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.LimitedApp.StartAsync(transport, GuardedLimit.Token);
        var store = server.Services.GetRequiredService<RocketStore>();

        using var without = await Create(server, transport, cancellationToken);
        await without.StatusCode.Should().BeEqualTo(HttpStatusCode.BadRequest);
        await store.Uses.Should().BeEqualTo(0);

        using var token = await server.GetTestClient().GetAsync("/token", cancellationToken);
        using var with = await Create(server, transport, cancellationToken, token);
        await with.IsSuccessStatusCode.Should().BeTrue();
        await store.Uses.Should().BeEqualTo(1);
    }

    // As for a controller written by hand: a route of the generated part would hide it.
    [Test]
    public async Task Should_Serve_A_Controller_Under_The_Route_Of_Its_Base_Class(CancellationToken cancellationToken)
    {
        await using var server = await Server.LimitedApp.StartAsync(GuardedTransport.Controller, GuardedLimit.Policies);
        var http = server.GetTestClient();

        using var admin = await http.PostAsync("/admin/AdminRockets/new", Json("""{"name":"Falcon"}"""), cancellationToken);
        await admin.StatusCode.Should().BeEqualTo(HttpStatusCode.Created);

        using var api = await http.PostAsync("/api/admin-rockets/new", Json("""{"name":"Falcon"}"""), cancellationToken);
        await api.StatusCode.Should().BeEqualTo(HttpStatusCode.NotFound);
    }

    // CreateRocket from another origin, wherever the server has it.
    private static async Task<HttpResponseMessage> Create(WebApplication server, GuardedTransport transport, CancellationToken cancellationToken, HttpResponseMessage? token = null)
    {
        var path = transport switch
        {
            GuardedTransport.GraphQL => "/graphql",
            GuardedTransport.MinimalApi => "/api/rockets",
            GuardedTransport.Controller => Paths(server).Single(path => path.StartsWith("api/", StringComparison.Ordinal)),
            GuardedTransport.Grpc or GuardedTransport.ProtoFirstGrpc => Paths(server).Single(path => path.EndsWith("/CreateRocket", StringComparison.Ordinal)),
            _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null),
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Version = HttpVersion.Version20 };
        request.Headers.Add("Origin", Server.LimitedApp.Partner);
        if (token is { })
        {
            request.Headers.Add("RequestVerificationToken", await token.Content.ReadAsStringAsync(cancellationToken));
            request.Headers.Add("Cookie", token.Headers.GetValues("Set-Cookie").Single().Split(';')[0]);
        }

        if (transport is GuardedTransport.Grpc or GuardedTransport.ProtoFirstGrpc)
        {
            // The message with its five bytes in front: its first member, the name, is eight characters long.
            request.Content = new ByteArrayContent([0, 0, 0, 0, 10, 10, 8, .. "Starship"u8]);
            request.Content.Headers.ContentType = new("application/grpc");
            request.Headers.TE.Add(new("trailers"));
        }
        else
        {
            request.Content = Json(transport is GuardedTransport.GraphQL ? """{"query":"mutation { createRocket(request: { name: \"Starship\" }) { id } }"}""" : """{"name":"Starship"}""");
        }

        return await server.GetTestClient().SendAsync(request, cancellationToken);
    }

    private static IEnumerable<string> Paths(IEndpointRouteBuilder server) =>
        server.DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>().Select(endpoint => endpoint.RoutePattern.RawText!).Distinct();

    private static string? Origin(HttpResponseMessage response) => response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins) ? origins.Single() : null;

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");
}
