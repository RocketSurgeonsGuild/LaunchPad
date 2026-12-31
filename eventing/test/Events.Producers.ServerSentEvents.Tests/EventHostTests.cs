using System.Net;
using System.Reflection;
using System.Text.Json;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Events.Producers.ServerSentEvents.Tests;

/// <summary>
///     An application that lists its events on event hosts and maps them pushes each event it publishes, as JSON, to the clients that are
///     connected to a host that lists it, and lets a client connect only when it passes the host's authorization.
/// </summary>
public class EventHostTests
{
    private static readonly RocketLaunched _launched = new(new("0198f3a0-0000-7000-8000-000000000001"), "39A", LaunchWindow.Backup);

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    // They are what one queue is for, which keeps the events of a host in order.
    [Test]
    public async Task Should_Have_One_Event_Host_For_The_Pushers_Of_All_Its_Events()
    {
        await using var app = await Application.Start();

        // LaunchEvents and CrewEvents list it, and each of them one more.
        var launched = Hosts<RocketLaunched>();
        await launched.Distinct().Count().Should().BeEqualTo(2);
        await launched.Contains(Hosts<MissionOutcome>().Single()).Should().BeTrue();
        await launched.Contains(Hosts<Rockets.Retired>().Single()).Should().BeTrue();
        await ( Hosts<MissionOutcome>().Single() == Hosts<Rockets.Retired>().Single() ).Should().BeFalse();

        object[] Hosts<TEvent>()
            where TEvent : notnull => [.. app.Services.GetServices<IEventPusher<TEvent>>().Select(pusher => pusher.EventHost)];
    }

    [Test]
    public async Task Should_Send_A_Published_Event_To_A_Connected_Client()
    {
        await using var app = await Application.Start();
        using var client = await app.Connect("/events/launch", "director");

        await app.Publish(_launched);

        var received = ( await client.Next() )!.Value;
        await received.EventType.Should().BeEqualTo("RocketLaunched");
        await received.Data.Should().BeEqualTo("""{"rocketId":"0198f3a0-0000-7000-8000-000000000001","pad":"39A","window":"backup"}""");
        await Guid.Parse(received.EventId!).Version.Should().BeEqualTo(7);
    }

    [Test]
    public async Task Should_Answer_A_Client_With_A_Stream_No_Proxy_Holds_Back()
    {
        await using var app = await Application.Start();
        using var client = await app.Connect("/events/launch", "director");

        await client.Response.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("text/event-stream");
        await client.Response.Headers.CacheControl!.NoStore.Should().BeTrue();
        await string.Join(',', client.Response.Headers.GetValues("X-Accel-Buffering")).Should().BeEqualTo("no");
        await client.Response.Content.Headers.ContentEncoding.Should().BeEquivalentTo(["identity"]);
    }

    // Policy, roles, and nothing at all, which asks for an authenticated user.
    [Test]
    [Arguments("/events/launch", null, HttpStatusCode.Unauthorized)]
    [Arguments("/events/launch", "tourist", HttpStatusCode.Forbidden)]
    [Arguments("/events/launch", "director", HttpStatusCode.OK)]
    [Arguments("/events/crew", null, HttpStatusCode.Unauthorized)]
    [Arguments("/events/crew", "tourist", HttpStatusCode.OK)]
    [Arguments("/events/staff", null, HttpStatusCode.Unauthorized)]
    [Arguments("/events/staff", "tourist", HttpStatusCode.Forbidden)]
    [Arguments("/events/staff", "engineer", HttpStatusCode.OK)]
    [Arguments("/live/countdown", null, HttpStatusCode.OK)]
    public async Task Should_Connect_Only_Clients_That_Pass_The_Hosts_Authorization(string route, string? role, HttpStatusCode expected)
    {
        await using var app = await Application.Start();

        using var response = await app.Request(route, role);

        await response.StatusCode.Should().BeEqualTo(expected);
    }

    // ASP.NET Core leaves the default policy out where the endpoint, or a group it is in, has a policy written in place.
    [Test]
    [Arguments(false, null, HttpStatusCode.Unauthorized)]
    [Arguments(false, "tourist", HttpStatusCode.OK)]
    [Arguments(true, null, HttpStatusCode.Unauthorized)]
    [Arguments(true, "tourist", HttpStatusCode.Forbidden)]
    [Arguments(true, "director", HttpStatusCode.OK)]
    public async Task Should_Keep_The_Default_Policy_Beside_One_Of_The_Application(bool strict, string? role, HttpStatusCode expected)
    {
        await using var app = await Application.Start(
            builder =>
            {
                if (strict) builder.Services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder().RequireRole("director").Build());
            },
            app =>
            {
                app.MapGroup("/grouped").RequireAuthorization(policy => policy.RequireAssertion(_ => true)).MapCrewEvents();
                app.MapGroup("/direct").MapCrewEvents().RequireAuthorization(policy => policy.RequireAssertion(_ => true));
            }
        );

        using var grouped = await app.Request("/grouped/events/crew", role);
        using var direct = await app.Request("/direct/events/crew", role);

        await grouped.StatusCode.Should().BeEqualTo(expected);
        await direct.StatusCode.Should().BeEqualTo(expected);
    }

    [Test]
    public async Task Should_Send_A_Refused_Client_Nothing()
    {
        await using var app = await Application.Start();
        var clients = (ServerSentEventsClients)app.Services.GetRequiredService(typeof(LaunchEvents).GetNestedTypes(BindingFlags.NonPublic).Single(type => type.IsAssignableTo(typeof(ServerSentEventsClients))));
        using var refused = await app.Request("/events/launch", "tourist");

        // The host knows no such client, and does know one it lets in.
        await clients.Count.Should().BeEqualTo(0);
        using var connected = await app.Connect("/events/launch", "director");
        await clients.Count.Should().BeEqualTo(1);
        await app.Publish(_launched);
        await connected.Next();
        await ( await refused.Content.ReadAsStringAsync(Cancellation) ).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Send_Each_Host_Only_The_Events_It_Lists()
    {
        await using var app = await Application.Start();
        using var launch = await app.Connect("/events/launch", "director");
        using var crew = await app.Connect("/events/crew", "tourist");
        using var everyone = await app.Connect("/live/countdown");

        await app.Publish(new Rockets.Retired(_launched.RocketId));
        await app.Publish(_launched);
        await app.Publish(new CountdownHeld("weather"));

        // Each stream is in order, so what comes first says what was not sent before it.
        var toLaunch = ( await launch.Next() )!.Value;
        var retired = ( await crew.Next() )!.Value;
        var toCrew = ( await crew.Next() )!.Value;
        var held = ( await everyone.Next() )!.Value;
        await toLaunch.EventType.Should().BeEqualTo("RocketLaunched");
        await retired.EventType.Should().BeEqualTo("RocketsRetired");
        await toCrew.EventType.Should().BeEqualTo("RocketLaunched");
        await held.EventType.Should().BeEqualTo("countdown.held");
        // One publish has one ID, whatever host carries it.
        await toCrew.EventId.Should().BeEqualTo(toLaunch.EventId);
        await retired.EventId.Should().NotBeEqualTo(toCrew.EventId);
    }

    [Test]
    public async Task Should_Send_An_Event_To_Every_Client()
    {
        await using var app = await Application.Start();
        using var first = await app.Connect("/live/countdown");
        using var second = await app.Connect("/live/countdown");

        await app.Publish(new CountdownHeld("weather"));

        await ( await first.Next() )!.Value.Data.Should().BeEqualTo("""{"reason":"weather"}""");
        await ( await second.Next() )!.Value.Data.Should().BeEqualTo("""{"reason":"weather"}""");
    }

    // A union is published and listed as the union, and written as its case.
    [Test]
    public async Task Should_Send_A_Union()
    {
        await using var app = await Application.Start();
        using var client = await app.Connect("/events/launch", "director");

        await app.Publish<MissionOutcome>(new Landed("LZ-1"));
        await app.Publish<MissionOutcome>(new Lost("T+72"));

        var landed = ( await client.Next() )!.Value;
        await landed.EventType.Should().BeEqualTo("MissionOutcome");
        await landed.Data.Should().BeEqualTo("""{"site":"LZ-1"}""");
        await ( await client.Next() )!.Value.Data.Should().BeEqualTo("""{"lastContact":"T+72"}""");
    }

    [Test]
    public async Task Should_Send_Json_Written_Over_Several_Lines()
    {
        await using var app = await Application.Start(builder => builder.Services.PostConfigure<HttpJsonOptions>(options => options.SerializerOptions.WriteIndented = true));
        using var client = await app.Connect("/live/countdown");

        await app.Publish(new CountdownHeld("weather"));

        var data = ( await client.Next() )!.Value.Data;
        await data.Should().Contain("\n");
        await JsonElement.Parse(data).GetProperty("reason").GetString().Should().BeEqualTo("weather");
    }

    [Test]
    public async Task Should_Publish_An_Event_No_Host_Lists()
    {
        await using var app = await Application.Start();

        await Assert.That(async () => await app.Publish(new PadCleaned("39A"))).ThrowsNothing();
    }

    [Test]
    public async Task Should_End_The_Stream_When_The_Application_Stops()
    {
        await using var app = await Application.Start();
        using var client = await app.Connect("/live/countdown");

        app.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();

        await ( await client.Next() ).HasValue.Should().BeFalse();
    }

    // The audience and version are of the event on one host, so the same event is documented differently on two.
    [Test]
    public async Task Should_Describe_The_Events_Of_Each_Host()
    {
        await using var app = await Application.Start();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();
        var hosts = endpoints.Where(e => e.Metadata.GetMetadata<EventHostMetadata>() is { })
                             .Select(e => (e.RoutePattern.RawText, Host: e.Metadata.GetMetadata<EventHostMetadata>()!))
                             .Select(e => $"{e.RawText} {e.Host.Name}: {string.Join(", ", e.Host.Events.Select(l => $"{l.Name} {l.EventType.Name} {l.DocumentName}"))}");

        await hosts.Should().BeEquivalentTo(
            [
                "/events/launch LaunchEvents: RocketLaunched RocketLaunched public-v2, MissionOutcome MissionOutcome internal",
                "/events/crew CrewEvents: RocketLaunched RocketLaunched private, RocketsRetired Retired internal",
                "/live/countdown PublicEvents: countdown.held CountdownHeld internal",
                "/events/staff StaffEvents: countdown.held CountdownHeld internal",
            ]
        );
    }

    // The AsyncAPI documents are written from the services, and find the route each host is mapped to by the same object on its endpoint.
    [Test]
    public async Task Should_Register_What_Each_Host_Sends_Once()
    {
        await using var app = await Application.Start(builder => builder.Services.AddLaunchEvents());

        var hosts = app.Services.GetServices<EventHostMetadata>().ToArray();
        var mapped = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.Select(e => e.Metadata.GetMetadata<EventHostMetadata>()).OfType<EventHostMetadata>();

        await hosts.Select(h => h.Name).Should().BeEquivalentTo(["LaunchEvents", "CrewEvents", "PublicEvents", "StaffEvents"]);
        await mapped.All(host => hosts.Any(h => ReferenceEquals(h, host))).Should().BeTrue();
    }

    // The documentation of an event in a referenced library comes from the library's documentation file.
    [Test]
    public async Task Should_Describe_The_Transport_And_The_Events()
    {
        await using var app = await Application.Start();
        var host = app.Services.GetServices<EventHostMetadata>().Single(h => h.Name == "PublicEvents");
        var held = host.Events.Single();

        await host.Description.Should().BeEqualTo("For everyone, on a route of its own.");
        await host.Protocol.Should().BeEqualTo("sse");
        await host.Server.Should().BeNull();
        await host.Route.Should().BeEqualTo("/live/countdown");
        await host.AddressBindings.Should().BeEqualTo("""{"x-sse":{"method":"GET","contentType":"text/event-stream"}}""");
        await held.Direction.Should().BeEqualTo(EventDirection.Send);
        await held.Description.Should().BeEqualTo("An event with a name of its own.");
        await held.Deprecation.Should().BeNull();
        await held.MessageBindings.Should().BeEqualTo("""{"x-sse":{"event":"countdown.held"}}""");
    }

    [Test]
    public async Task Should_Let_The_Host_Configure_Its_Endpoint()
    {
        await using var app = await Application.Start();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints;

        var customised = endpoints.Where(e => e.Metadata.GetMetadata<string>() == "customised").Select(e => e.DisplayName);

        await customised.Should().BeEquivalentTo(["PublicEvents (server-sent events)"]);
    }

    [Test]
    public async Task Should_Stay_Out_Of_The_OpenApi_Document()
    {
        await using var app = await Application.Start();
        using var client = app.GetTestClient();

        var document = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), Cancellation);

        await document.Should().NotContain("/events/");
        await document.Should().NotContain("/live/");
    }

    [Test]
    public async Task Should_Declare_Events_Without_A_Mediator()
    {
        var references = typeof(RocketLaunched).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        await references.Where(name => name.StartsWith("Keryx", StringComparison.Ordinal) || name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)).Should().BeEmpty();
    }
}
