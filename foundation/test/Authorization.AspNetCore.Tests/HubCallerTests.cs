using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace Authorization.AspNetCore.Tests;

/// <summary>The caller of the requests a SignalR hub sends: the user who opened the connection.</summary>
public class HubCallerTests
{
    private static CancellationToken Cancellation => Application.Cancellation;

    private static Task<WebApplication> Start(Action<WebApplicationBuilder>? configure = null) =>
        Application.Start(app => app.MapHub<LaunchHub>("/hub"), builder =>
        {
            builder.Services.AddSignalR();
            configure?.Invoke(builder);
        });

    [Test]
    public async Task Should_Have_The_User_Who_Opened_The_Connection()
    {
        await using var app = await Start();
        await using var alice = app.Hub("/hub", Application.Alice);
        await using var bob = app.Hub("/hub", Application.Bob);
        await using var nobody = app.Hub("/hub", null);
        await Task.WhenAll(alice.StartAsync(Cancellation), bob.StartAsync(Cancellation), nobody.StartAsync(Cancellation));

        await ( await alice.InvokeAsync<string>("WhoAmI", Cancellation) ).Should().BeEqualTo("alice");
        await ( await bob.InvokeAsync<string>("WhoAmI", Cancellation) ).Should().BeEqualTo("bob");
        await ( await nobody.InvokeAsync<string>("WhoAmI", Cancellation) ).Should().BeEqualTo("Unauthorized");
        await ( await alice.StreamAsync<string>("Watch", Cancellation).ToListAsync(Cancellation) ).Should().BeEquivalentTo(["alice", "alice"]);
    }

    [Test]
    public async Task Should_Have_The_User_When_The_Connection_Opens_And_Closes()
    {
        await using var app = await Start();
        var seen = app.Services.GetRequiredService<Seen>();
        await using var bob = app.Hub("/hub", Application.Bob);
        await bob.StartAsync(Cancellation);
        await ( await seen.Next("connected bob") ).Should().BeEqualTo("bob");
        await bob.StopAsync(Cancellation);
        await ( await seen.Next("disconnected bob") ).Should().BeEqualTo("bob");
    }

    [Test]
    [Arguments(false, "Unauthorized")]
    [Arguments(true, "alice")]
    public async Task Should_Have_No_Caller_In_A_Scope_That_Code_Opens_Unless_It_Is_Given_One(bool withCaller, string expected)
    {
        await using var app = await Start();
        await using var alice = app.Hub("/hub", Application.Alice);
        await alice.StartAsync(Cancellation);
        await ( await alice.InvokeAsync<string>("FromItsOwnScope", withCaller, Cancellation) ).Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_End_The_Caller_With_The_Call()
    {
        ISender? kept = null;
        await using var app = await Start(builder => builder.Services.AddSignalR(options => options.AddFilter(new KeepsTheSender(sender => kept = sender))));
        await using var alice = app.Hub("/hub", Application.Alice);
        await alice.StartAsync(Cancellation);
        await ( await alice.InvokeAsync<string>("WhoAmI", Cancellation) ).Should().BeEqualTo("alice");
        // The connection is still open, and its user is alice.
        await ( await HttpCallerTests.Refused(async () => ( await kept!.Send(new WhoAmI.Request()) ).Text()) ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Have_The_User_In_The_Application_s_Own_Filters()
    {
        string? before = null;
        // Added before the joints run, so it would come first.
        await using var app = await Start(builder => builder.Services.AddSignalR(options => options.AddFilter(new SendsFirst(name => before = name))));
        await using var bob = app.Hub("/hub", Application.Bob);
        await bob.StartAsync(Cancellation);
        await bob.InvokeAsync<string>("WhoAmI", Cancellation);
        await before.Should().BeEqualTo("bob");
    }

    [Test]
    public async Task Should_Guard_One_Method_Of_A_Hub()
    {
        await using var app = await Application.Start(
            app =>
            {
                app.MapHub<LaunchHub>("/hub");
                // SignalR checks a method whoever may open the connection.
                app.MapHub<OpenHub>("/open");
            },
            builder => builder.Services.AddSignalR()
        );
        foreach (var route in (string[])["/hub", "/open"])
        {
            await using var alice = app.Hub(route, Application.Alice);
            await using var bob = app.Hub(route, Application.Bob);
            await using var nobody = app.Hub(route, null);
            await Task.WhenAll(alice.StartAsync(Cancellation), bob.StartAsync(Cancellation), nobody.StartAsync(Cancellation));
            await ( await alice.InvokeAsync<string>("Launch", Cancellation) ).Should().BeEqualTo("alice");
            await Assert.That(async () => await bob.InvokeAsync<string>("Launch", Cancellation)).Throws<HubException>().WithMessageContaining("unauthorized");
            await Assert.That(async () => await nobody.InvokeAsync<string>("Launch", Cancellation)).Throws<HubException>().WithMessageContaining("unauthorized");
            await ( await bob.InvokeAsync<string>("WhoAmI", Cancellation) ).Should().BeEqualTo("bob");
        }
    }

    private sealed class KeepsTheSender(Action<ISender> keep) : IHubFilter
    {
        public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
        {
            var sender = invocationContext.ServiceProvider.GetRequiredService<ISender>();
            await sender.Send(new WhoAmI.Request());
            keep(sender);
            return await next(invocationContext);
        }
    }

    private sealed class SendsFirst(Action<string> answer) : IHubFilter
    {
        public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
        {
            answer(( await invocationContext.ServiceProvider.GetRequiredService<ISender>().Send(new WhoAmI.Request()) ).Text());
            return await next(invocationContext);
        }
    }
}
