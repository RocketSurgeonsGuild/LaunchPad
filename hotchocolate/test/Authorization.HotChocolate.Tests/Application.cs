using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using HotChocolate.Execution.Configuration;

using Keryx;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Authorization.HotChocolate.Tests;

/// <summary>A GraphQL server wired by its joints, whose clients say who they are in a header.</summary>
internal static class Application
{
    /// <summary>Alice may launch and read, Bob is signed in and may read, and Dana is the director.</summary>
    public const string Alice = "alice;scope=rockets:write rockets:read logs:read";
    public const string Bob = "bob;scope=rockets:read";
    public const string Dana = "dana;director=yes";

    /// <summary>The test's, which the code that runs in the application doesn't have.</summary>
    public static CancellationToken Cancellation => TestContext.Current?.Execution.CancellationToken ?? CancellationToken.None;

    public static async Task<WebApplication> Start(Action<IRequestExecutorBuilder>? graphQL = null, Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddAuthentication("Header").AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("Header", null);
        // Authentication brings data protection, whose keys would be the developer's own.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorizationBuilder().AddPolicy("Director", policy => policy.RequireClaim("director"));
        builder.Services.AddSingleton<Listeners>().AddSingleton<KeptSenders>();
        var schema = builder.Services.AddGraphQLServer().AddLaunches();
        graphQL?.Invoke(schema);
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.UseWebSockets();
        app.MapGraphQL();
        map?.Invoke(app);
        try
        {
            await app.StartAsync(Cancellation);
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }

        return app;
    }

    public static IRequestExecutorBuilder AddLaunches(this IRequestExecutorBuilder schema) =>
        schema.AddQueryType<Query>().AddMutationType().AddLaunchesMutations().AddSubscriptionType<Subscription>().AddTypeExtension<NewsBatches>().AddInMemorySubscriptions().AddDataLoader<WhoLoader>();

    /// <summary>Sends an operation over HTTP as a user, or as nobody.</summary>
    public static async Task<JsonNode> Post(this WebApplication app, string? user, string query, string path = "/graphql")
    {
        using var client = app.GetTestClient();
        if (user is { }) client.DefaultRequestHeaders.Add("X-User", user);
        using var response = await client.PostAsync(path, new StringContent(new JsonObject { ["query"] = query }.ToJsonString(), Encoding.UTF8, "application/json"), Cancellation);
        return ( await response.Content.ReadFromJsonAsync<JsonNode>(Cancellation) )!;
    }

    /// <summary>Begins a subscription over HTTP, whose events come as server-sent events.</summary>
    public static async Task<StreamReader> Listen(this WebApplication app, string? user, string query)
    {
        var client = app.GetTestClient();
        var request = new HttpRequestMessage(HttpMethod.Post, "/graphql")
        {
            Content = new StringContent(new JsonObject { ["query"] = query }.ToJsonString(), Encoding.UTF8, "application/json"),
            Headers = { { "Accept", "text/event-stream" } },
        };
        if (user is { }) request.Headers.Add("X-User", user);
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Cancellation);
        return new(await response.Content.ReadAsStreamAsync(Cancellation));
    }

    public static async Task<JsonNode> NextEvent(this StreamReader events)
    {
        while (await events.ReadLineAsync(Cancellation) is { } line)
        {
            if (line.StartsWith("data: {", StringComparison.Ordinal)) return JsonNode.Parse(line["data: ".Length..])!;
        }

        throw new InvalidOperationException("The server ended the subscription.");
    }

    /// <summary>The field's value, or the code of the error it has.</summary>
    public static string Answer(this JsonNode result, string field) =>
        result["errors"] is JsonArray errors ? string.Join(", ", errors.Select(error => (string?)error!["extensions"]?["code"] ?? (string?)error["message"])) : result["data"]![field]!.ToString();
}

public sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public static ClaimsPrincipal User(string user)
    {
        var parts = user.Split(';');
        return new(new ClaimsIdentity([new(ClaimTypes.Name, parts[0]), .. parts.Skip(1).Select(it => it.Split('=')).Select(it => new Claim(it[0], it[1]))], "Header"));
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(Request.Headers["X-User"] is [{ } user] ? AuthenticateResult.Success(new(User(user), Scheme.Name)) : AuthenticateResult.NoResult());
}

/// <summary>Counts who has subscribed, so that no event is sent before.</summary>
public sealed class Listeners
{
    private readonly SemaphoreSlim _added = new(0);

    public void Add() => _added.Release();

    public async Task Wait(int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (!await _added.WaitAsync(TimeSpan.FromSeconds(30), Application.Cancellation)) throw new TimeoutException("Nobody subscribed.");
        }
    }
}

/// <summary>The senders of service scopes by whose they are, for a test to use once the scope has ended.</summary>
public sealed class KeptSenders
{
    private readonly ConcurrentDictionary<string, ISender> _kept = new();

    public void Keep(string who, ISender sender) => _kept[who] = sender;
    public ISender this[string who] => _kept[who];
}

/// <summary>A client of the <c>graphql-transport-ws</c> protocol, which is one WebSocket.</summary>
internal sealed class Connection(WebSocket socket) : IAsyncDisposable
{
    private int _operations;

    public static async Task<Connection> Open(WebApplication app, string? user, string path = "/graphql", JsonObject? payload = null)
    {
        var server = app.GetTestServer();
        var client = server.CreateWebSocketClient();
        client.SubProtocols.Add("graphql-transport-ws");
        if (user is { }) client.ConfigureRequest = request => request.Headers["X-User"] = user;
        var connection = new Connection(await client.ConnectAsync(new UriBuilder(server.BaseAddress) { Scheme = "ws", Path = path }.Uri, Application.Cancellation));
        await connection.Send(new() { ["type"] = "connection_init", ["payload"] = payload ?? [] });
        var answer = await connection.Receive();
        return answer["type"]?.ToString() == "connection_ack"
            ? connection
            : throw new InvalidOperationException("The server didn't accept the connection.");
    }

    /// <summary>Starts an operation without waiting for an answer.</summary>
    public Task Subscribe(string query) =>
        Send(new() { ["id"] = $"{++_operations}", ["type"] = "subscribe", ["payload"] = new JsonObject { ["query"] = query } });

    /// <summary>The next result of the operation that runs.</summary>
    public async Task<JsonNode> Next()
    {
        while (true)
        {
            var message = await Receive();
            switch (message["type"]!.ToString())
            {
                case "next": return message["payload"]!;
                case "error": return new JsonObject { ["errors"] = message["payload"]!.DeepClone() };
                default:
                    break;
            }
        }
    }

    public async Task<JsonNode> Execute(string query)
    {
        await Subscribe(query);
        return await Next();
    }

    public async ValueTask DisposeAsync()
    {
        if (socket.State == WebSocketState.Open) await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None);
        socket.Dispose();
    }

    private Task Send(JsonObject message) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, Application.Cancellation);

    private async Task<JsonNode> Receive()
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(Application.Cancellation);
        patience.CancelAfter(TimeSpan.FromSeconds(30));
        using var text = new MemoryStream();
        var buffer = new byte[4096];
        while (true)
        {
            var part = await socket.ReceiveAsync(buffer, patience.Token);
            if (part.MessageType == WebSocketMessageType.Close) throw new InvalidOperationException($"The server closed the connection: {part.CloseStatusDescription}");
            text.Write(buffer, 0, part.Count);
            if (part.EndOfMessage) return JsonNode.Parse(text.ToArray())!;
        }
    }
}
