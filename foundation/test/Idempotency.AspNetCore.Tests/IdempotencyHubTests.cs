using System.Security.Claims;

using Idempotency.Tests;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.AspNetCore.Tests;

/// <summary>
///     Idempotency keys that users send through a method of a SignalR hub, where there may be no HTTP request: nobody gets another user's answer,
///     and an application that names the callers of its hub can use keys there.
/// </summary>
public class IdempotencyHubTests
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Fail_Without_An_Http_Request()
    {
        await using var app = await Start();
        await using var alice = await Connect(app, "alice");
        await using var bob = await Connect(app, "bob");

        foreach (var hub in new[] { alice, bob })
        {
            var thrown = await Assert.That(async () => await Launch(hub)).Throws<HubException>();
            await thrown!.Message.Should().Contain("was sent with an idempotency key by a caller that can't be told from others");
        }

        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(0);
    }

    // These are one request that lasts as long as the connection, so its user is known where it has one.
    [Test]
    [Arguments(HttpTransportType.WebSockets)]
    [Arguments(HttpTransportType.ServerSentEvents)]
    public async Task Should_Keep_The_Users_Of_Connections_Apart_And_Refuse_One_Without(HttpTransportType transport)
    {
        await using var app = await Start();
        await using var alice = await Connect(app, "alice", transport);
        await using var bob = await Connect(app, "bob", transport);
        await using var unknown = await Connect(app, null, transport);

        var first = await Launch(alice);

        await ( await Launch(bob) ).Should().NotBeEqualTo(first);
        await ( await Launch(alice) ).Should().BeEqualTo(first);
        await Assert.That(async () => await Launch(unknown)).Throws<HubException>();
        await app.Services.GetRequiredService<Handled>().Count.Should().BeEqualTo(2);
    }

    [Test]
    [Arguments(HttpTransportType.LongPolling)]
    [Arguments(HttpTransportType.WebSockets)]
    public async Task Should_Keep_Users_Apart_That_The_Documented_Filter_Names(HttpTransportType transport)
    {
        await using var app = await Start(OwnScope);
        await using var alice = await Connect(app, "alice", transport);
        // The same ID from another issuer, and one user behind a gateway that has an identity of its own.
        await using var other = await Connect(app, "alice@https://other.test", transport);
        await using var behind = await Connect(app, "gateway;alice", transport);
        await using var bobBehind = await Connect(app, "gateway;bob", transport);
        await using var nobody = await Connect(app, null, transport);
        HubConnection[] hubs = [alice, other, behind, bobBehind, nobody];

        var answers = new List<Guid>();
        foreach (var hub in hubs) answers.Add(await Launch(hub));

        await answers.Distinct().Count().Should().BeEqualTo(hubs.Length);
        foreach (var (hub, answer) in hubs.Zip(answers)) await ( await Launch(hub) ).Should().BeEqualTo(answer);
    }

    /// <summary>A queue whose consumer Alice's call started goes on when the call is over, and not as Alice.</summary>
    [Test]
    public async Task Should_Not_Name_The_Caller_Of_The_Documented_Filter_Once_The_Call_Is_Over()
    {
        await using var app = await Start(OwnScope);
        await using var alice = await Connect(app, "alice");
        var over = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        app.Services.GetRequiredService<Background>().Until = over.Task;

        await alice.InvokeAsync(nameof(LaunchHub.Start), Cancellation);
        over.SetResult();

        await ( await app.Services.GetRequiredService<Background>().Caller.Task.WaitAsync(Cancellation) ).IsUnknown.Should().BeTrue();
    }

    private static void OwnScope(IServiceCollection services)
    {
        services.AddSingleton<IIdempotencyScope, CallIdempotencyScope>();
        services.AddSingleton<Background>();
        services.AddSignalR(static options => options.AddFilter<IdempotencyHubFilter>());
    }

    private static Task<Guid> Launch(HubConnection hub) => hub.InvokeAsync<Guid>(nameof(LaunchHub.Launch), "launch-1", Cancellation);

    private static async Task<WebApplication> Start(Action<IServiceCollection>? configure = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSignalR(static options => options.EnableDetailedErrors = true);
        builder.Services.AddSingleton<Handled>();
        builder.Services.AddJsonTypeInfoResolver(IdempotencyJsonContext.Default);
        configure?.Invoke(builder.Services);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.Use(
            static (context, next) =>
            {
                if (context.Request.Headers["X-User"] is [{ } users]) context.User = new(users.Split(';').Select(Identity));
                return next(context);
            }
        );
        app.UseWebSockets();
        app.MapHub<LaunchHub>("/launches");
        await app.StartAsync(Cancellation);
        return app;
    }

    // With long polling the requests of a client come and go, and the hub runs outside all of them.
    private static async Task<HubConnection> Connect(WebApplication app, string? user, HttpTransportType transport = HttpTransportType.LongPolling)
    {
        var server = app.GetTestServer();
        var hub = new HubConnectionBuilder()
                 .WithUrl(
                      new Uri(server.BaseAddress, "launches"),
                      transport,
                      options =>
                      {
                          if (user is { }) options.Headers.Add("X-User", user);
                          options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                          options.WebSocketFactory = async (context, cancellationToken) =>
                          {
                              var client = server.CreateWebSocketClient();
                              if (user is { }) client.ConfigureRequest = request => request.Headers["X-User"] = user;
                              return await client.ConnectAsync(context.Uri, cancellationToken);
                          };
                      }
                  )
                 .Build();
        await hub.StartAsync(Cancellation);
        return hub;
    }

    // "name" or "name@issuer".
    private static ClaimsIdentity Identity(string user) =>
        user.Split('@') is [var name, var issuer] ? new([new(ClaimTypes.NameIdentifier, name, null, issuer)], "Test") : new([new(ClaimTypes.NameIdentifier, user)], "Test");

    private sealed class Background(IIdempotencyScope scope)
    {
        public Task Until { get; set; } = Task.CompletedTask;
        public TaskCompletionSource<IdempotencyCaller> Caller { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task Run()
        {
            await Until;
            Caller.SetResult(scope.GetCaller());
        }
    }

    private sealed class LaunchHub(ISender sender) : Hub
    {
        public void Start([FromServices] Background background) => _ = background.Run();

        public async Task<Guid> Launch(string key) => ( (Launch)( await sender.Send(new LaunchRocket.Request("Falcon") { IdempotencyKey = new(key) }, Context.ConnectionAborted) ).Value! ).Id;
    }
}
