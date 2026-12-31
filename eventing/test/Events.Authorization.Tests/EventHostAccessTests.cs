using System.Net;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Events.Authorization.Tests;

/// <summary>Who may connect to an event host with access rules.</summary>
public class EventHostAccessTests
{
    [Test]
    [Arguments("/launch", null, HttpStatusCode.Unauthorized)]
    [Arguments("/launch", "crew:read", HttpStatusCode.Forbidden)]
    [Arguments("/launch", "launches:read", HttpStatusCode.OK)]
    [Arguments("/crew", null, HttpStatusCode.Unauthorized)]
    [Arguments("/crew", "none", HttpStatusCode.OK)]
    [Arguments("/pad-updates/negotiate", null, HttpStatusCode.Unauthorized)]
    [Arguments("/pad-updates/negotiate", "launches:read", HttpStatusCode.Forbidden)]
    [Arguments("/pad-updates/negotiate", "crew:read", HttpStatusCode.Forbidden)]
    [Arguments("/pad-updates", null, HttpStatusCode.Unauthorized)]
    [Arguments("/pad-updates", "launches:read", HttpStatusCode.Forbidden)]
    public async Task Should_Ask_The_Rules_Of_The_Host(string route, string? scopes, HttpStatusCode expected)
    {
        await using var app = await Application.Start();
        using var response = await app.Request(await Routes.Of(app, route), scopes);
        await response.StatusCode.Should().BeEqualTo(expected);
    }

    // As for a request: what a client has to ask its token for.
    [Test]
    public async Task Should_Say_Which_Scopes_Are_Missing()
    {
        await using var app = await Application.Start();
        using var response = await app.Request(await Routes.Of(app, "/launch"), "crew:read");
        await response.Headers.WwwAuthenticate.ToString().Should().BeEqualTo("Bearer error=\"insufficient_scope\", scope=\"launches:read\"");
    }

    [Test]
    public async Task Should_Send_Events_To_Who_May_Connect()
    {
        await using var app = await Application.Start();
        using var stream = await app.Request(await Routes.Of(app, "/launch"), "launches:read");
        await app.Publish(new Launched("39A"));
        await ( await stream.First() ).Should().Contain("39A");
    }

    [Test]
    [MatrixDataSource]
    public async Task Should_Ask_The_Rules_Of_A_Hub([Matrix(null, "launches:read", "launches:read crew:write")] string? scopes, [Matrix(false, true)] bool skipsNegotiation)
    {
        await using var app = await Application.Start();
        var isLetIn = scopes?.Contains("crew:write", StringComparison.Ordinal) is true;
        // Without the negotiation nothing but the endpoint of the connection itself is asked.
        await using var client = app.Client(await Routes.Of(app, "/pad-updates"), scopes, skipsNegotiation);
        if (isLetIn) await client.StartAsync(Application.Cancellation);
        else await Assert.That(async () => await client.StartAsync(Application.Cancellation)).Throws<Exception>();
        await client.State.Should().BeEqualTo(isLetIn ? HubConnectionState.Connected : HubConnectionState.Disconnected);
    }

    // A rule is added to what the application asks of everybody, and never replaces it.
    [Test]
    [Arguments("/crew")]
    [Arguments("/launch")]
    [Arguments("/pad-updates/negotiate")]
    public async Task Should_Go_On_Asking_The_Default_Policy(string route)
    {
        var method = route.EndsWith("negotiate", StringComparison.Ordinal) ? HttpMethod.Post : HttpMethod.Get;
        await using var app = await Application.Start(
            builder => builder.Services.Configure<AuthorizationOptions>(options => options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(it => it.User.FindFirst("scope")!.Value.Contains("badge", StringComparison.Ordinal)).Build())
        );
        using var without = await app.Request(await Routes.Of(app, route), "launches:read crew:read", method);
        await without.StatusCode.Should().BeEqualTo(HttpStatusCode.Forbidden);
        using var with = await app.Request(await Routes.Of(app, route), "launches:read crew:read badge", method);
        await with.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Not_Start_With_A_Guarded_Host_In_An_Anonymous_Group()
    {
        (string Endpoint, Action<WebApplication> Map)[] open =
        [
            ("LaunchEvents", app => app.MapGroup("/open").AllowAnonymous().MapLaunchEvents()),
            ("CrewEvents", app => app.MapGroup("/open").AllowAnonymous().MapCrewEvents()),
            ("/pad-updates", app => app.MapGroup("/open").AllowAnonymous().MapPadUpdates()),
            ("LaunchEvents", app => app.MapLaunchEvents().AllowAnonymous()),
        ];
        foreach (var (endpoint, map) in open) await Assert.That(async () => await Application.Start(map: map)).Throws<InvalidOperationException>().WithMessageContaining(endpoint);
    }

    // It comes after the check of the endpoint itself: ASP.NET Core runs what a group adds last after that.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Open_A_Guarded_Host_That_A_Group_Opens_Last([Matrix(false, true)] bool hasJoints, [Matrix("/launch", "/pad-updates", "/pad-updates/negotiate")] string route)
    {
        static void Map(WebApplication app)
        {
            var open = app.MapGroup("");
            ( (IEndpointConventionBuilder)open ).Finally(static builder => builder.Metadata.Add(new AllowAnonymousAttribute()));
            open.MapLaunchEvents();
            open.MapPadUpdates();
        }

        if (hasJoints)
        {
            await Assert.That(async () => await Application.Start(map: Map)).Throws<InvalidOperationException>().WithMessageContaining("LaunchEvents");
            return;
        }

        await using var app = WithoutJoints();
        app.UseAuthentication();
        app.UseAuthorization();
        Map(app);
        await app.StartAsync(Application.Cancellation);
        var path = await Routes.Of(app, route);
        await Assert.That(async () => await app.Request(path, null, route.EndsWith("negotiate", StringComparison.Ordinal) ? HttpMethod.Post : HttpMethod.Get)).Throws<InvalidOperationException>().WithMessageContaining("anonymous");
    }

    // Nothing but the endpoint guards the events, and the check of all endpoints comes with the joint.
    [Test]
    public async Task Should_Not_Open_A_Guarded_Host_In_An_Application_Without_Joints()
    {
        await using var app = WithoutJoints();
        var open = app.MapGroup("/open").AllowAnonymous();
        open.MapLaunchEvents();
        await Assert.That(() => ( (IEndpointRouteBuilder)app ).DataSources.SelectMany(source => source.Endpoints).ToArray()).Throws<InvalidOperationException>().WithMessageContaining("LaunchEvents");
    }

    private static WebApplication WithoutJoints()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorization();
        builder.Services.AddJsonTypeInfoResolver(EventsJsonContext.Default);
        builder.Services.AddLaunchEvents().AddPadUpdates();
        return builder.Build();
    }
}
