extern alias keryxserver;
using System.Net;
using System.Text;
using System.Text.Json;
using Api.Functional.Keryx.Contracts;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;
using ProtoFirst = keryxserver::Api.Functional.Keryx.Server.ProtoFirst;
using Server = keryxserver::Api.Functional.Keryx.Server;

namespace Api.Functional.Tests;

/// <summary>What became of a call: it reached the operation, or the server turned the caller away.</summary>
public enum Outcome
{
    Answered,
    Unauthenticated,
    Forbidden,

    /// <summary>No operation answers at that address.</summary>
    NotFound,
}

/// <summary>
///     The authorization settings of <c>[Operation&lt;T&gt;]</c> (<c>Policy</c>, <c>Roles</c>, <c>AuthenticationSchemes</c>, <c>AllowAnonymous</c>)
///     on a running server of each transport: the Guarded* hosts of the fixture server. A caller that is turned away never reaches the handler.
/// </summary>
public class AuthorizationTests
{
    /// <summary>The transports that enforce every setting.</summary>
    private static readonly GuardedTransport[] Transports =
        [GuardedTransport.MinimalApi, GuardedTransport.Controller, GuardedTransport.Grpc, GuardedTransport.ProtoFirstGrpc];

    /// <summary>An operation, the caller's roles by the default scheme and by the Badge scheme (null for no such header), and what it gets.</summary>
    private static readonly (string Operation, string? Roles, string? Badge, Outcome Outcome)[] Callers =
    [
        // Both policies.
        ("ListRockets", null, null, Outcome.Unauthenticated),
        ("ListRockets", "crew", null, Outcome.Forbidden),
        ("ListRockets", "night", null, Outcome.Forbidden),
        ("ListRockets", "crew,night", null, Outcome.Answered),
        // Either role.
        ("CreateRocket", null, null, Outcome.Unauthenticated),
        ("CreateRocket", "crew", null, Outcome.Forbidden),
        ("CreateRocket", "pilot", null, Outcome.Answered),
        ("CreateRocket", "engineer", null, Outcome.Answered),
        // A policy, a role and a scheme at once.
        ("EditRocket", null, null, Outcome.Unauthenticated),
        ("EditRocket", "crew,pilot", null, Outcome.Unauthenticated),
        ("EditRocket", null, "crew", Outcome.Forbidden),
        ("EditRocket", null, "pilot", Outcome.Forbidden),
        ("EditRocket", null, "crew,pilot", Outcome.Answered),
        // A scheme, on an operation without a response.
        ("DeleteRocket", null, null, Outcome.Unauthenticated),
        ("DeleteRocket", "crew,pilot", null, Outcome.Unauthenticated),
        ("DeleteRocket", null, "visitor", Outcome.Answered),
        // A union, and a stream of them.
        ("LaunchRocket", null, null, Outcome.Unauthenticated),
        ("LaunchRocket", "pilot", null, Outcome.Forbidden),
        ("LaunchRocket", "crew", null, Outcome.Answered),
        ("ListLaunches", null, null, Outcome.Unauthenticated),
        ("ListLaunches", "pilot", null, Outcome.Forbidden),
        ("ListLaunches", "crew", null, Outcome.Answered),
    ];

    public static IEnumerable<(GuardedTransport Transport, string Operation, string? Roles, string? Badge, Outcome Outcome)> Cases() =>
        from transport in Transports from caller in Callers select (transport, caller.Operation, caller.Roles, caller.Badge, caller.Outcome);

    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task Should_Enforce_The_Settings_Of_An_Operation(
        GuardedTransport transport,
        string operation,
        string? roles,
        string? badge,
        Outcome outcome,
        CancellationToken cancellationToken
    )
    {
        await using var server = await Server.GuardedApp.StartAsync(transport);
        var store = server.Services.GetRequiredService<RocketStore>();
        var id = store.Add("Falcon");
        var before = store.Uses;

        var answer = await Call(server, transport, operation, id, roles, badge, cancellationToken);

        await answer.Should().BeEqualTo(outcome);
        // The handler ran for the callers that got an answer, and for no others.
        await ( store.Uses > before ).Should().BeEqualTo(outcome == Outcome.Answered);
    }

    // The fallback policy asks for an authenticated user wherever nothing else is said, so only AllowAnonymous lets this caller in.
    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.ProtoFirstGrpc)]
    public async Task Should_Allow_Anonymous_Callers(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.GuardedApp.StartAsync(transport, fallback: true);
        var id = server.Services.GetRequiredService<RocketStore>().Add("Falcon");

        await ( await Call(server, transport, "GetRocket", id, null, null, cancellationToken) ).Should().BeEqualTo(Outcome.Answered);
    }

    // DeleteRocket names a scheme and nothing else, so it is the default policy that says who may call it. ASP.NET Core leaves that policy out
    // where the endpoint, or a group it is in, has a policy written in place.
    [Test]
    [MatrixDataSource]
    public async Task Should_Keep_The_Default_Policy_Beside_One_Of_The_Application(
        [Matrix(GuardedTransport.MinimalApi, GuardedTransport.Controller, GuardedTransport.Grpc, GuardedTransport.ProtoFirstGrpc)] GuardedTransport transport,
        [Matrix(GuardedPolicy.None, GuardedPolicy.Group, GuardedPolicy.Endpoint)] GuardedPolicy policy,
        CancellationToken cancellationToken
    )
    {
        await using var server = await Server.GuardedApp.StartAsync(transport, policy: policy);
        await using var strict = await Server.GuardedApp.StartAsync(transport, policy: policy, defaultRole: "director");
        var id = Guid.NewGuid();
        Task<Outcome> Delete(WebApplication app, string? roles, string? badge) => Call(app, transport, "DeleteRocket", id, roles, badge, cancellationToken);

        await ( await Delete(server, null, null) ).Should().BeEqualTo(Outcome.Unauthenticated);
        await ( await Delete(server, "director", null) ).Should().BeEqualTo(Outcome.Unauthenticated);
        await ( await Delete(server, null, "visitor") ).Should().BeEqualTo(Outcome.Answered);
        await ( await Delete(strict, null, null) ).Should().BeEqualTo(Outcome.Unauthenticated);
        await ( await Delete(strict, null, "visitor") ).Should().BeEqualTo(Outcome.Forbidden);
        await ( await Delete(strict, null, "director") ).Should().BeEqualTo(Outcome.Answered);
        await strict.Services.GetRequiredService<RocketStore>().Uses.Should().BeEqualTo(1);
    }

    // The other settings say themselves who may call, whatever the default policy asks for.
    [Test]
    [Arguments(GuardedTransport.MinimalApi)]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.ProtoFirstGrpc)]
    public async Task Should_Not_Add_The_Default_Policy_To_Other_Settings(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.GuardedApp.StartAsync(transport, policy: GuardedPolicy.Group, defaultRole: "director");
        var id = server.Services.GetRequiredService<RocketStore>().Add("Falcon");

        await ( await Call(server, transport, "GetRocket", id, null, null, cancellationToken) ).Should().BeEqualTo(Outcome.Answered);
        await ( await Call(server, transport, "CreateRocket", id, "pilot", null, cancellationToken) ).Should().BeEqualTo(Outcome.Answered);
        await ( await Call(server, transport, "EditRocket", id, null, "crew,pilot", cancellationToken) ).Should().BeEqualTo(Outcome.Answered);
        await ( await Call(server, transport, "LaunchRocket", id, "crew", null, cancellationToken) ).Should().BeEqualTo(Outcome.Answered);
    }

    // [Host], a scope beside [Authorize] and, on a controller, an MVC filter: what these transports read on a host's class works as written.
    [Test]
    [Arguments(GuardedTransport.Controller)]
    [Arguments(GuardedTransport.Grpc)]
    [Arguments(GuardedTransport.ProtoFirstGrpc)]
    public async Task Should_Enforce_The_Attributes_Its_Transport_Reads_On_A_Class(GuardedTransport transport, CancellationToken cancellationToken)
    {
        await using var server = await Server.GuardedApp.StartAsync(transport);
        var store = server.Services.GetRequiredService<RocketStore>();
        Task<Outcome> Create(string? roles) => Call(server, transport, "CreateRestrictedRocket", Guid.Empty, roles, null, cancellationToken);

        // The proto-first service has the rpcs of the guarded one, which answers every other host name.
        if (transport != GuardedTransport.ProtoFirstGrpc) await ( await Create("scope:launch") ).Should().BeEqualTo(Outcome.NotFound);
        server.GetTestServer().BaseAddress = new($"http://{Server.GuardedApp.RestrictedHost}/");
        await ( await Create(null) ).Should().BeEqualTo(Outcome.Unauthenticated);
        await ( await Create("crew") ).Should().BeEqualTo(Outcome.Forbidden);
        if (transport == GuardedTransport.Controller) await ( await Create("scope:launch,grounded") ).Should().BeEqualTo(Outcome.Forbidden);
        await store.Uses.Should().BeEqualTo(0);
        await ( await Create("scope:launch") ).Should().BeEqualTo(Outcome.Answered);
        await store.Uses.Should().BeEqualTo(1);
    }

    [Test]
    [Arguments("createGuardedRocket", null, Outcome.Unauthenticated)]
    [Arguments("createGuardedRocket", "crew", Outcome.Forbidden)]
    [Arguments("createGuardedRocket", "engineer", Outcome.Answered)]
    [Arguments("editGuardedRocket", null, Outcome.Unauthenticated)]
    [Arguments("editGuardedRocket", "crew", Outcome.Forbidden)]
    [Arguments("editGuardedRocket", "night", Outcome.Forbidden)]
    [Arguments("editGuardedRocket", "crew,night", Outcome.Answered)]
    [Arguments("launchGuardedRocket", null, Outcome.Unauthenticated)]
    [Arguments("launchGuardedRocket", "pilot", Outcome.Forbidden)]
    [Arguments("launchGuardedRocket", "crew", Outcome.Answered)]
    [Arguments("deleteGuardedRocket", null, Outcome.Answered)]
    public async Task Should_Enforce_The_Settings_Of_A_Mutation(string field, string? roles, Outcome outcome, CancellationToken cancellationToken)
    {
        await using var server = await Server.GuardedApp.StartAsync(GuardedTransport.GraphQL);
        var store = server.Services.GetRequiredService<RocketStore>();
        var id = store.Add("Falcon");
        var before = store.Uses;
        using var http = Client(server, roles, null);
        var mutation = field switch
        {
            "createGuardedRocket" => $$"""mutation { {{field}}(request: { name: "Starship" }) { id } }""",
            "editGuardedRocket" => $$"""mutation { {{field}}(request: { id: "{{id}}", name: "Starship" }) { id } }""",
            "launchGuardedRocket" => $$"""mutation { {{field}}(request: { id: "{{id}}" }) { id } }""",
            _ => $$"""mutation { {{field}}(request: { id: "{{id}}" }) }""",
        };

        using var response = await http.PostAsync("graphql", Json(new { query = mutation }), cancellationToken);
        var answer = JsonElement.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        var code = answer.TryGetProperty("errors", out var errors) ? errors[0].GetProperty("extensions").GetProperty("code").GetString() : null;
        await code.Should().BeEqualTo(GraphQLCodes[outcome]);
        await ( store.Uses > before ).Should().BeEqualTo(outcome == Outcome.Answered);
    }

    private static readonly Dictionary<Outcome, string?> GraphQLCodes = new()
    {
        [Outcome.Answered] = null,
        [Outcome.Unauthenticated] = "AUTH_NOT_AUTHENTICATED",
        [Outcome.Forbidden] = "AUTH_NOT_AUTHORIZED",
    };

    private static Task<Outcome> Call(WebApplication server, GuardedTransport transport, string operation, Guid id, string? roles, string? badge, CancellationToken cancellationToken) =>
        transport switch
        {
            GuardedTransport.Grpc => Grpc(server, roles, badge, (channel, options) => CodeFirst(channel, operation, id, options, cancellationToken), cancellationToken),
            GuardedTransport.ProtoFirstGrpc => Grpc(server, roles, badge, (channel, options) => Proto(channel, operation, id, options, cancellationToken), cancellationToken),
            GuardedTransport.MinimalApi or GuardedTransport.Controller => Http(server, operation, id, roles, badge, cancellationToken),
            GuardedTransport.GraphQL => throw new ArgumentException("A GraphQL field is called by its name.", nameof(transport)),
            _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null),
        };

    private static async Task<Outcome> Http(WebApplication server, string operation, Guid id, string? roles, string? badge, CancellationToken cancellationToken)
    {
        using var http = Client(server, roles, badge);
        using var response = await ( operation switch
        {
            "GetRocket" => http.GetAsync($"api/guarded/{id}", cancellationToken),
            "ListRockets" => http.GetAsync("api/guarded/all", cancellationToken),
            "CreateRestrictedRocket" => http.PostAsync("api/restricted/new", Json(new { name = "Starship" }), cancellationToken),
            "CreateRocket" => http.PostAsync("api/guarded/new", Json(new { name = "Starship" }), cancellationToken),
            "EditRocket" => http.PutAsync($"api/guarded/{id}", Json(new { name = "Starship" }), cancellationToken),
            "DeleteRocket" => http.DeleteAsync($"api/guarded/{id}", cancellationToken),
            "LaunchRocket" => http.PostAsync($"api/guarded/{id}/launch", Json(new { }), cancellationToken),
            "ListLaunches" => http.GetAsync("api/guarded/launches", cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, null),
        } );
        // A stream's handler runs while its items are read.
        await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return Outcome.Unauthenticated;
        if (response.StatusCode == HttpStatusCode.Forbidden) return Outcome.Forbidden;
        if (response.StatusCode == HttpStatusCode.NotFound) return Outcome.NotFound;
        response.EnsureSuccessStatusCode();
        return Outcome.Answered;
    }

    private static async Task<Outcome> Grpc(WebApplication server, string? roles, string? badge, Func<GrpcChannel, CallOptions, Task> call, CancellationToken cancellationToken)
    {
        using var channel = GrpcChannel.ForAddress(server.GetTestServer().BaseAddress, new() { HttpHandler = server.GetTestServer().CreateHandler() });
        var headers = new Metadata();
        if (roles is { }) headers.Add(Server.GuardedApp.RolesHeader, roles);
        if (badge is { }) headers.Add(Server.GuardedApp.BadgeHeader, badge);
        try
        {
            await call(channel, new(headers, cancellationToken: cancellationToken));
            return Outcome.Answered;
        }
        catch (RpcException error) when (error.StatusCode is StatusCode.Unauthenticated or StatusCode.PermissionDenied or StatusCode.Unimplemented)
        {
            return error.StatusCode switch
            {
                StatusCode.Unauthenticated => Outcome.Unauthenticated,
                StatusCode.PermissionDenied => Outcome.Forbidden,
                StatusCode.OK => throw new NotImplementedException(),
                StatusCode.Cancelled => throw new NotImplementedException(),
                StatusCode.Unknown => throw new NotImplementedException(),
                StatusCode.InvalidArgument => throw new NotImplementedException(),
                StatusCode.DeadlineExceeded => throw new NotImplementedException(),
                StatusCode.NotFound => throw new NotImplementedException(),
                StatusCode.AlreadyExists => throw new NotImplementedException(),
                StatusCode.ResourceExhausted => throw new NotImplementedException(),
                StatusCode.FailedPrecondition => throw new NotImplementedException(),
                StatusCode.Aborted => throw new NotImplementedException(),
                StatusCode.OutOfRange => throw new NotImplementedException(),
                StatusCode.Unimplemented => throw new NotImplementedException(),
                StatusCode.Internal => throw new NotImplementedException(),
                StatusCode.Unavailable => throw new NotImplementedException(),
                StatusCode.DataLoss => throw new NotImplementedException(),
                _ => Outcome.NotFound,
            };
        }
    }

    private static async Task CodeFirst(GrpcChannel channel, string operation, Guid id, CallContext context, CancellationToken cancellationToken)
    {
        var rockets = channel.CreateGrpcService<Server.IGuardedRocketsServiceContract>();
        switch (operation)
        {
            case "GetRocket": await rockets.GetRocket(new GetRocket.Request(id), context); break;
            case "ListRockets": await Read(rockets.ListRockets(new ListRockets.Request(null), context), cancellationToken); break;
            case "CreateRestrictedRocket":
                await channel.CreateGrpcService<Server.IRestrictedRocketsServiceContract>().CreateRocket(new CreateRocket.Request("Starship"), context);
                break;
            case "CreateRocket": await rockets.CreateRocket(new CreateRocket.Request("Starship"), context); break;
            case "EditRocket": await rockets.EditRocket(new EditRocket.Request(id, "Starship"), context); break;
            case "DeleteRocket": await rockets.DeleteRocket(new DeleteRocket.Request(id), context); break;
            case "LaunchRocket": await rockets.LaunchRocket(new LaunchRocket.Request(id), context); break;
            case "ListLaunches": await Read(rockets.ListLaunches(new ListLaunches.Request(null), context), cancellationToken); break;
            default: throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
        }
    }

    private static async Task Proto(GrpcChannel channel, string operation, Guid guid, CallOptions options, CancellationToken cancellationToken)
    {
        var rockets = new ProtoFirst.Rockets.RocketsClient(channel);
        var launches = new ProtoFirst.Launches.LaunchesClient(channel);
        var id = guid.ToString();
        switch (operation)
        {
            case "GetRocket": await rockets.GetRocketAsync(new() { Id = id }, options); break;
            case "ListRockets":
                using (var list = rockets.ListRockets(new() { Name = "Falcon" }, options)) await Read(list.ResponseStream.ReadAllAsync(cancellationToken), cancellationToken);
                break;
            case "CreateRestrictedRocket" or "CreateRocket": await rockets.CreateRocketAsync(new() { Name = "Starship" }, options); break;
            case "EditRocket": await rockets.EditRocketAsync(new() { Id = id, Name = "Starship" }, options); break;
            case "DeleteRocket": await rockets.DeleteRocketAsync(new() { Id = id }, options); break;
            case "LaunchRocket": await launches.LaunchRocketAsync(new() { Id = id }, options); break;
            case "ListLaunches":
                using (var list = launches.ListLaunches(new() { Name = "Falcon" }, options)) await Read(list.ResponseStream.ReadAllAsync(cancellationToken), cancellationToken);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
        }
    }

    private static async Task Read<T>(IAsyncEnumerable<T> items, CancellationToken cancellationToken)
    {
        await foreach (var _ in items.WithCancellation(cancellationToken)) { }
    }

    private static System.Net.Http.HttpClient Client(WebApplication server, string? roles, string? badge)
    {
        var http = server.GetTestClient();
        if (roles is { }) http.DefaultRequestHeaders.Add(Server.GuardedApp.RolesHeader, roles);
        if (badge is { }) http.DefaultRequestHeaders.Add(Server.GuardedApp.BadgeHeader, badge);
        return http;
    }

    private static StringContent Json(object value) => new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
}
