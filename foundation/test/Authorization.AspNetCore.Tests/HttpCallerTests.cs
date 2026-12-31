using System.Net.WebSockets;
using System.Security.Claims;
using System.Text;
using Joinery.Dovetail;
using Joinery.Dovetail.Attributes;
using Joinery.Dovetail.Joints;
using Keryx;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Authorization.AspNetCore.Joints;
using Rocket.Surgery.LaunchPad.Authorization.Joints;

namespace Authorization.AspNetCore.Tests;

/// <summary>The caller of the requests an HTTP request sends, and of the scopes that code opens in it.</summary>
public class HttpCallerTests
{
    private static async Task<string> Who(IServiceProvider services) =>
        ( await services.GetRequiredService<ISender>().Send(new WhoAmI.Request(), Application.Cancellation) ).Text();

    [Test]
    public async Task Should_Have_The_User_Of_The_Request()
    {
        await using var app = await Application.Start(app => app.MapGet("/who", Who));
        await ( await app.Client(Application.Alice).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("alice");
        await ( await app.Client(Application.Bob).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("bob");
        await ( await app.Client(null).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    [Arguments(false, "Unauthorized")]
    [Arguments(true, "alice")]
    public async Task Should_Have_No_Caller_In_A_Scope_That_Code_Opens_Unless_It_Is_Given_One(bool withCaller, string expected)
    {
        await using var app = await Application.Start(
            app => app.MapGet("/who", async (ISender sender) => ( await sender.Send(new SendsFromItsOwnScope.Request(withCaller)) ).Text())
        );
        await ( await app.Client(Application.Alice).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_End_A_Caller_With_The_Request()
    {
        var kept = new TaskCompletionSource<ISender>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var app = await Application.Start(
            app => app.MapGet(
                "/who",
                async (ISender sender) =>
                {
                    var who = ( await sender.Send(new WhoAmI.Request()) ).Text();
                    kept.TrySetResult(sender);
                    return who;
                }
            ),
            // It goes on answering alice, as the user of the ended request isn't around here.
            builder => builder.Services.AddScoped<ICallerProvider, AlwaysAlice>()
        );
        await ( await app.Client(Application.Alice).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("alice");

        // The first message made the sender, which works without its scope: only the end of the caller stands between it and alice's rights.
        var sender = await kept.Task;
        // The client can have the answer before the server is done with the request.
        await Assert.That(async () => ( await sender.Send(new WhoAmI.Request(), Application.Cancellation) ).Text()).Eventually(who => who.IsEqualTo("Unauthorized"), TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task Should_End_A_Caller_That_Was_Handed_On_With_Its_Scope()
    {
        ISender? kept = null;
        string? again = null;
        await using var app = await Application.Start(
            app => app.MapGet(
                "/who",
                async (IServiceProvider services, IServiceScopeFactory scopes) =>
                {
                    string first;
                    await using (var scope = scopes.CreateAsyncScopeWithCallerOf(services))
                    {
                        kept = scope.ServiceProvider.GetRequiredService<ISender>();
                        first = ( await kept.Send(new WhoAmI.Request()) ).Text();
                    }

                    again = ( await kept.Send(new WhoAmI.Request()) ).Text();
                    return first;
                }
            )
        );
        await ( await app.Client(Application.Alice).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("alice");
        await again.Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_End_A_Caller_That_Was_Handed_On_With_The_Request_It_Is_Of()
    {
        AsyncServiceScope? background = null;
        await using var app = await Application.Start(
            app => app.MapGet(
                "/who",
                async (IServiceProvider services, IServiceScopeFactory scopes) =>
                {
                    background = scopes.CreateAsyncScopeWithCallerOf(services);
                    return await Who(background.Value.ServiceProvider);
                }
            )
        );
        await ( await app.Client(Application.Alice).GetStringAsync("/who", Application.Cancellation) ).Should().BeEqualTo("alice");
        await using var left = background!.Value;
        await ( await Refused(() => Who(left.ServiceProvider)) ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Not_Borrow_The_Request_In_Whose_Call_A_Singleton_Runs()
    {
        // Somebody else's scope, used while alice's request is the ambient one.
        await using var app = await Application.Start(
            app =>
            {
                var bobs = app.Services.CreateAsyncScope();
                app.Lifetime.ApplicationStopped.Register(bobs.Dispose);
                app.MapGet("/ambient", () => Who(bobs.ServiceProvider));
                app.MapGet("/background", async (IServiceScopeFactory scopes) => await Task.Run(async () =>
                {
                    await using var scope = scopes.CreateAsyncScope();
                    return await Who(scope.ServiceProvider);
                }));
            }
        );
        await ( await app.Client(Application.Alice).GetStringAsync("/ambient", Application.Cancellation) ).Should().BeEqualTo("Unauthorized");
        await ( await app.Client(Application.Alice).GetStringAsync("/background", Application.Cancellation) ).Should().BeEqualTo("Unauthorized");
    }

    // The services of a request are disposed before ASP.NET Core takes its context away.
    [Test]
    public async Task Should_Have_No_Caller_While_A_Request_That_Has_Ended_Is_Still_Around()
    {
        await using var app = await Application.Start(app => app.MapGet("/who", Who));
        var request = app.Services.CreateAsyncScope();
        await using var other = app.Services.CreateAsyncScope();
        app.Services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { RequestServices = request.ServiceProvider, User = new(new ClaimsIdentity([new(ClaimTypes.Name, "alice")], "Test")) };
        var ended = request.ServiceProvider.GetRequiredService<ICallerProvider>();
        await ( await ended.GetCallerAsync(Application.Cancellation) )!.Identity!.Name.Should().BeEqualTo("alice");

        await request.DisposeAsync();

        await ( await ended.GetCallerAsync(Application.Cancellation) ).Should().BeNull();
        await ( await other.ServiceProvider.GetRequiredService<ICallerProvider>().GetCallerAsync(Application.Cancellation) ).Should().BeNull();
    }

    // What runs on the connection may sign its user in itself. So a request that nobody signed in for doesn't say there that nobody is.
    [Test]
    [Arguments(Application.Alice, "alice", "alice")]
    [Arguments(null, "nobody", "unknown")]
    public async Task Should_Know_On_A_WebSocket_Only_A_User_Who_Is_Signed_In(string? user, string request, string connection)
    {
        await using var app = await Application.Start(
            app => app.Map(
                "/caller",
                async (HttpContext http, ICallerProvider provider) =>
                {
                    var caller = await provider.GetCallerAsync(http.RequestAborted) is { } known ? known.Identity?.Name ?? "nobody" : "unknown";
                    if (!http.WebSockets.IsWebSocketRequest)
                    {
                        await http.Response.WriteAsync(caller, http.RequestAborted);
                        return;
                    }

                    using var socket = await http.WebSockets.AcceptWebSocketAsync();
                    await socket.SendAsync(Encoding.UTF8.GetBytes(caller), WebSocketMessageType.Text, true, http.RequestAborted);
                }
            )
        );
        var server = app.GetTestServer();
        var sockets = server.CreateWebSocketClient();
        if (user is { }) sockets.ConfigureRequest = opening => opening.Headers["X-User"] = user;
        using var client = await sockets.ConnectAsync(new Uri(server.BaseAddress, "/caller"), Application.Cancellation);
        var buffer = new byte[64];
        var message = await client.ReceiveAsync(buffer, Application.Cancellation);

        await Encoding.UTF8.GetString(buffer, 0, message.Count).Should().BeEqualTo(connection);
        await ( await app.Client(user).GetStringAsync("/caller", Application.Cancellation) ).Should().BeEqualTo(request);
    }

    // As code that makes one by hand to call something that asks for it.
    [Test]
    public async Task Should_Not_Take_The_User_Of_A_Request_Without_Services()
    {
        await using var app = await Application.Start(_ => { });
        await using var scope = app.Services.CreateAsyncScope();
        app.Services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = new(new ClaimsIdentity([new(ClaimTypes.Name, "alice")], "Test")) };

        await ( await scope.ServiceProvider.GetRequiredService<ICallerProvider>().GetCallerAsync(Application.Cancellation) ).Should().BeNull();
    }

    [Test]
    public async Task Should_Hand_On_Nobody_Where_There_Is_No_Caller()
    {
        await using var app = await Application.Start(_ => { });
        await using var outer = app.Services.CreateAsyncScope();
        await using var inner = app.Services.GetRequiredService<IServiceScopeFactory>().CreateAsyncScopeWithCallerOf(outer.ServiceProvider);
        await ( await Who(inner.ServiceProvider) ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Keep_An_Application_s_Own_Provider_And_Hand_Its_Caller_On()
    {
        await using var app = await Application.Start(
            app => app.MapGet("/who", async (ISender sender) => ( await sender.Send(new SendsFromItsOwnScope.Request(true)) ).Text()),
            builder => builder.Services.AddScoped<ICallerProvider, FirstScopeOnly>().AddSingleton<StrongBox>()
        );
        await ( await app.Client(Application.Bob).GetStringAsync("/who", Application.Cancellation) ).Should().StartWith("carol");
    }

    // As a library's joint does, which runs once the core package has registered its services.
    [Test]
    public async Task Should_Keep_A_Provider_That_Is_Added_Where_There_Is_None()
    {
        await using var app = await Application.Start(_ => { }, builder => builder.Services.AddSingleton<ProviderJoint.Asked>());
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICallerProvider>().Should().BeOfType(typeof(ProviderJoint.Nobody));
    }

    // The scope of an HTTP request is disposed after the client has its answer.
    private sealed class AlwaysAlice : ICallerProvider
    {
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) =>
            new(new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.Name, "alice")], Application.Scheme)));
    }

    internal static async Task<string> Refused(Func<Task<string>> send)
    {
        var until = DateTimeOffset.UtcNow.AddSeconds(20);
        while (true)
        {
            var answer = await send();
            if (answer == "Unauthorized" || DateTimeOffset.UtcNow > until) return answer;
            await Task.Delay(20, Application.Cancellation);
        }
    }

    private sealed class StrongBox
    {
        public FirstScopeOnly? First { get; set; }
    }

    // Knows its caller in the scope it is asked in first, as a provider that reads something of the scope does.
    private sealed class FirstScopeOnly(StrongBox box) : ICallerProvider
    {
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken)
        {
            box.First ??= this;
            return new(box.First == this ? new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.Name, "carol")], "Test")) : null);
        }
    }
}

/// <summary>Adds a provider between LaunchPad's two packages, for the test that asks for it.</summary>
[DovetailExport]
[AfterJoint<AuthorizationJoint>]
[BeforeJoint<AuthorizationAspNetCoreJoint>]
public sealed class ProviderJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        if (services.Any(static it => it.ServiceType == typeof(Asked))) services.TryAddScoped<ICallerProvider, Nobody>();
    }

    internal sealed class Asked;

    internal sealed class Nobody : ICallerProvider
    {
        public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken) => new((ClaimsPrincipal?)null);
    }
}
