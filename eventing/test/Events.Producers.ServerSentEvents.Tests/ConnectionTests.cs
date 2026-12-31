using System.Net;

using Events.Producers.ServerSentEvents.Tests.Contracts;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.ServerSentEvents.Tests;

/// <summary>
///     How long a client stays connected, and how many can be.
/// </summary>
public class ConnectionTests
{
    private const string Crew = "/events/crew";
    private const string Everyone = "/live/countdown";

    private readonly FakeTimeProvider _time = new(new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero));

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_End_The_Stream_When_The_Sign_In_Expires()
    {
        await using var app = await Start();
        using var client = await app.Connect(Crew, "tourist", expires: In(10));

        _time.Advance(TimeSpan.FromMinutes(9));
        await app.Publish(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await ( await client.Next() )!.Value.EventType.Should().BeEqualTo("RocketLaunched");
        _time.Advance(TimeSpan.FromMinutes(1));

        await ( await client.Next() ).HasValue.Should().BeFalse();
    }

    // ASP.NET Core forgets the expiry with the user it is from.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_End_The_Stream_Of_A_Client_Whose_User_A_Middleware_Replaced(bool beforeAuthorization)
    {
        await using var app = await Start(map: app => Application.ReplaceUser(app, beforeAuthorization));
        using var client = await app.Connect(Crew, "tourist", expires: In(10));
        var old = In(10);

        _time.Advance(TimeSpan.FromMinutes(10));

        await ( await client.Next() ).HasValue.Should().BeFalse();
        using var refused = await app.Request(Crew, "tourist", expires: old);
        await refused.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
    }

    // A timer doesn't notice it, nor that a machine was asleep.
    [Test]
    public async Task Should_End_The_Stream_When_The_Clock_Is_Put_Forward()
    {
        await using var app = await Start();
        using var client = await app.Connect(Crew, "tourist", expires: In(10));

        _time.AdjustTime(In(60));
        await app.Publish(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));

        await ( await client.Next() ).HasValue.Should().BeFalse();
    }

    // It signs in again and goes on. The old token is not worth another connection, even where authentication lets it in for a while.
    [Test]
    public async Task Should_Connect_Again_With_A_New_Sign_In_Only()
    {
        await using var app = await Start();
        using var first = await app.Connect(Crew, "tourist", expires: In(10));
        var old = In(10);
        _time.Advance(TimeSpan.FromMinutes(10));
        await ( await first.Next() ).HasValue.Should().BeFalse();

        using var refused = await app.Request(Crew, "tourist", expires: old);
        // Its host names the authentication scheme.
        using var refusedStaff = await app.Request("/events/staff", "engineer", expires: old);
        using var again = await app.Connect(Crew, "tourist", expires: In(10));

        await refused.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await refusedStaff.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await app.Publish(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await ( await again.Next() )!.Value.EventType.Should().BeEqualTo("RocketLaunched");
    }

    [Test]
    [Arguments("no expiry")]
    [Arguments("switched off")]
    [Arguments("anonymous")]
    [Arguments("signed in where nobody has to")]
    [Arguments("in a year")]
    public async Task Should_Keep_The_Others_Connected(string who)
    {
        await using var app = await Start(options => options.CloseOnAuthenticationExpiration = who != "switched off");
        using var client = who switch
        {
            "no expiry" => await app.Connect(Crew, "tourist"),
            "switched off" => await app.Connect(Crew, "tourist", expires: In(10)),
            "anonymous" => await app.Connect(Everyone),
            "in a year" => await app.Connect(Crew, "tourist", expires: In(60 * 24 * 365)),
            _ => await app.Connect(Everyone, "tourist", expires: In(10)),
        };

        _time.Advance(TimeSpan.FromDays(2));

        await app.Publish(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await app.Publish(new CountdownHeld("weather"));
        string next;
        do
        {
            next = ( await client.Next() )!.Value.EventType;
        } while (next == "message");
        await next.Should().BeEqualTo(who is "anonymous" or "signed in where nobody has to" ? "countdown.held" : "RocketLaunched");
    }

    // Every host counts, a client that isn't known by an ID only for all, and one that leaves makes room.
    [Test]
    public async Task Should_Refuse_A_Client_Over_The_Limit_Of_Its_User()
    {
        await using var app = await Start(options => options.MaxConnectionsPerUser = 2);
        using var first = await app.Connect(Crew, "tourist", "ada");
        using var second = await app.Connect("/events/staff", "engineer", "ada");

        using var third = await app.Request(Crew, "tourist", "ada");
        using var other = await app.Connect(Crew, "tourist", "grace");
        using var unknown = await app.Connect(Crew, "tourist");
        using var unknown2 = await app.Connect(Crew, "tourist");
        using var unknown3 = await app.Connect(Crew, "tourist");

        await third.StatusCode.Should().BeEqualTo(HttpStatusCode.TooManyRequests);
        await third.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        first.Dispose();
        await Until(app, Crew, "ada");
    }

    [Test]
    [NotInParallel]
    public async Task Should_Say_How_Many_Clients_Each_Host_Has()
    {
        const string clients = "launchpad.events.clients";
        using var metrics = new EventMetrics();
        await using var app = await Start();
        using var first = await app.Connect(Crew, "tourist", "ada");
        using var second = await app.Connect(Crew, "tourist", "ada");
        using var other = await app.Connect(Everyone);

        // Not who they are.
        await metrics.Now(clients).Should().BeEquivalentTo([$"{typeof(CrewEvents)} server_sent_events: 2", $"{typeof(PublicEvents)} server_sent_events: 1"]);

        first.Dispose();
        other.Dispose();
        // The server hears of it a moment later.
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        while (!metrics.Now(clients).SequenceEqual([$"{typeof(CrewEvents)} server_sent_events: 1", $"{typeof(PublicEvents)} server_sent_events: 0"])) await Task.Delay(20, limit.Token);
    }

    [Test]
    public async Task Should_Refuse_A_Client_Over_The_Limit_Of_The_Instance()
    {
        await using var app = await Start(options => options.MaxConnections = 2);
        using var first = await app.Connect(Crew, "tourist", "ada");
        using var second = await app.Connect(Everyone);

        using var third = await app.Request(Crew, "tourist", "grace");

        await third.StatusCode.Should().BeEqualTo(HttpStatusCode.ServiceUnavailable);
        await third.Content.Headers.ContentType!.MediaType.Should().BeEqualTo("application/problem+json");
        second.Dispose();
        await Until(app, Crew, "grace");
    }

    [Test]
    public async Task Should_Have_No_Limit_When_It_Is_Turned_Off()
    {
        await using var app = await Start(options => (options.MaxConnections, options.MaxConnectionsPerUser) = (null, null));
        List<Connection> clients = [];

        for (var i = 0; i < 101; i++) clients.Add(await app.Connect(Crew, "tourist", "ada"));

        await clients.Count.Should().BeEqualTo(101);
        foreach (var client in clients) client.Dispose();
    }

    [Test]
    public async Task Should_Have_Limits_By_Default()
    {
        var options = new ServerSentEventsOptions();

        await options.MaxConnectionsPerUser.Should().BeEqualTo(100);
        await options.MaxConnections.Should().BeEqualTo(10_000);
        await options.CloseOnAuthenticationExpiration.Should().BeTrue();
        await Assert.That(() => options.MaxConnections = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => options.MaxConnectionsPerUser = 0).Throws<ArgumentOutOfRangeException>();
    }

    // The server hears of a client that left a moment later.
    private static async Task Until(WebApplication app, string route, string user)
    {
        while (true)
        {
            using var response = await app.Request(route, "tourist", user);
            if (response.IsSuccessStatusCode) return;
            await Task.Delay(20, Cancellation);
        }
    }

    private DateTimeOffset In(int minutes) => _time.GetUtcNow().AddMinutes(minutes);

    private Task<WebApplication> Start(Action<ServerSentEventsOptions>? configure = null, Action<WebApplication>? map = null) =>
        Application.Start(
            builder =>
            {
                builder.Services.AddSingleton<TimeProvider>(_time);
                if (configure is { }) builder.Services.Configure(configure);
            },
            map
        );
}
