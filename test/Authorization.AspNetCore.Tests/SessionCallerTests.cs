using System.Net;
using System.Security.Claims;

using Keryx;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.Extensions.DependencyInjection;

namespace Authorization.AspNetCore.Tests;

/// <summary>The caller of the requests a Blazor Server session sends: its own user, whoever set it off.</summary>
public class SessionCallerTests
{
    private static Task<WebApplication> Start() =>
        Application.Start(
            app =>
            {
                app.UseAntiforgery();
                app.MapPost("/news", async (LaunchPadNews news) => await news.Announce());
                app.MapRazorComponents<LaunchDocument>().AddInteractiveServerRenderMode();
            },
            builder =>
            {
                builder.Services.AddRazorComponents().AddInteractiveServerComponents();
                builder.Services.AddCascadingAuthenticationState();
                // A session ends as soon as its connection does.
                builder.Services.Configure<CircuitOptions>(options => options.DisconnectedCircuitMaxRetained = 0);
            }
        );

    [Test]
    public async Task Should_Have_The_Session_s_Own_User_When_Another_Session_Sets_It_Off()
    {
        await using var app = await Start();
        var seen = app.Services.GetRequiredService<Seen>();
        await using var alice = await Session.Open(app, Application.Alice);
        await using var bob = await Session.Open(app, Application.Bob);
        await using var nobody = await Session.Open(app, null);
        await ( await seen.Next("alice opened") ).Should().BeEqualTo("alice");
        await ( await seen.Next("bob opened") ).Should().BeEqualTo("bob");
        await ( await seen.Next("nobody opened") ).Should().BeEqualTo("Unauthorized");

        await alice.Click();

        await ( await seen.Next("alice heard") ).Should().BeEqualTo("alice");
        await ( await seen.Next("bob heard") ).Should().BeEqualTo("bob");
        await ( await seen.Next("bob rendered") ).Should().BeEqualTo("bob");
        await ( await seen.Next("nobody heard") ).Should().BeEqualTo("Unauthorized");
        await ( await seen.Next("nobody rendered") ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Have_The_Session_s_Own_User_When_A_Request_Sets_It_Off()
    {
        await using var app = await Start();
        var seen = app.Services.GetRequiredService<Seen>();
        await using var bob = await Session.Open(app, Application.Bob);

        using var answer = await app.Client(Application.Alice).PostAsync("/news", null, Application.Cancellation);
        await answer.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);

        await ( await seen.Next("bob heard") ).Should().BeEqualTo("bob");
        await ( await seen.Next("bob rendered") ).Should().BeEqualTo("bob");
    }

    [Test]
    public async Task Should_End_The_Caller_With_The_Session()
    {
        await using var app = await Start();
        var bob = await Session.Open(app, Application.Bob);
        var services = await app.Services.GetRequiredService<KeptSenders>().Get("bob");
        var sender = services.GetRequiredService<ISender>();
        await  ( await sender.Send(new WhoAmI.Request()) ).Text() .Should().BeEqualTo("bob");

        await bob.DisposeAsync();

        await ( await HttpCallerTests.Refused(async () => ( await sender.Send(new WhoAmI.Request()) ).Text()) ).Should().BeEqualTo("Unauthorized");
    }

    [Test]
    public async Task Should_Ask_Who_The_User_Is_With_Every_Request()
    {
        await using var app = await Start();
        await using var bob = await Session.Open(app, Application.Bob);
        var services = await app.Services.GetRequiredService<KeptSenders>().Get("bob");
        var sender = services.GetRequiredService<ISender>();
        await  ( await sender.Send(new WhoAmI.Request()) ).Text() .Should().BeEqualTo("bob");

        // What a revalidating provider does for a user who was signed out.
        ( (IHostEnvironmentAuthenticationStateProvider)services.GetRequiredService<AuthenticationStateProvider>() )
           .SetAuthenticationState(Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()))));

        await  ( await sender.Send(new WhoAmI.Request()) ).Text() .Should().BeEqualTo("Unauthorized");
    }

    [Test]
    [Arguments(false, "Unauthorized")]
    [Arguments(true, "bob")]
    public async Task Should_Have_No_Caller_In_A_Scope_That_Code_Opens_Unless_It_Is_Given_One(bool withCaller, string expected)
    {
        await using var app = await Start();
        await using var bob = await Session.Open(app, Application.Bob);
        var services = await app.Services.GetRequiredService<KeptSenders>().Get("bob");
        var answer = await services.GetRequiredService<ISender>().Send(new SendsFromItsOwnScope.Request(withCaller));
        await answer.Text().Should().BeEqualTo(expected);
    }
}
