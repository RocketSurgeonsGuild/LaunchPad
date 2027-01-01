using System.Net;

using Events.Producers.ServerSentEvents.Tests.Contracts;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;
using Rocket.Surgery.LaunchPad.Tests;

namespace Events.Producers.SignalR.Tests;

/// <summary>
///     How long a client stays connected, and how many can be. SignalR has a clock of its own for the first, which is the real one.
/// </summary>
public class ConnectionTests
{
    private const string Crew = "/events/crew";
    private const string Everyone = "/live/countdown";
    private const string Own = "/own";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    [Arguments(HttpTransportType.WebSockets)]
    [Arguments(HttpTransportType.ServerSentEvents)]
    [Arguments(HttpTransportType.LongPolling)]
    public async Task Should_Disconnect_A_Client_When_Its_Sign_In_Expires(HttpTransportType transport)
    {
        var time = Behind();
        await using var app = await Application.Start(builder => AddClock(builder, time), Scan.Map);
        await using var scan = await Scan.Hold(app);
        var expires = time.GetUtcNow().AddMinutes(10);
        await using var connection = app.Client(Crew, "tourist", transport, expires: expires);
        var closed = Closed(connection);

        await connection.Connect();
        scan.GoOn();
        await closed.WaitAsync(Wait.Limit, Cancellation);
        time.Advance(TimeSpan.FromMinutes(10));

        // One whose host names the authentication scheme, and one whose host doesn't.
        foreach (var (route, role) in new[] { (Crew, "tourist"), ("/events/staff", "engineer") })
        {
            await using var old = app.Client(route, role, transport, expires: expires);
            await ( await Assert.That(() => old.StartAsync(Cancellation)).Throws<HttpRequestException>() )!.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        }

        await using var again = new Listener(app.Client(Crew, "tourist", transport, expires: DateTimeOffset.UtcNow.AddMinutes(10)), ["RocketLaunched"]);
        await again.Connection.Connect();
        await app.Push(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await ( await again.Next() ).Method.Should().BeEqualTo("RocketLaunched");
    }

    // ASP.NET Core forgets the expiry with the user it is from.
    [Test]
    [Arguments(HttpTransportType.WebSockets, true)]
    [Arguments(HttpTransportType.ServerSentEvents, false)]
    [Arguments(HttpTransportType.LongPolling, true)]
    public async Task Should_Disconnect_A_Client_Whose_User_A_Middleware_Replaced(HttpTransportType transport, bool beforeAuthorization)
    {
        var time = Behind();
        await using var app = await Application.Start(
            builder => AddClock(builder, time),
            app =>
            {
                Application.ReplaceUser(app, beforeAuthorization);
                Scan.Map(app);
            }
        );
        await using var scan = await Scan.Hold(app);
        await using var connection = app.Client(Crew, "tourist", transport, expires: time.GetUtcNow().AddMinutes(10));
        var closed = Closed(connection);

        await connection.Connect();
        scan.GoOn();

        await closed.WaitAsync(Wait.Limit, Cancellation);
        await using var old = app.Client(Crew, "tourist", transport, expires: time.GetUtcNow().AddSeconds(-1));
        await ( await Assert.That(() => old.StartAsync(Cancellation)).Throws<HttpRequestException>() )!.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
    }

    // The host's own ConfigureConnections comes last. A host for everyone lets a client in again without a sign-in.
    [Test]
    [Arguments(Crew, true, true)]
    [Arguments(Crew, false, false)]
    [Arguments("/events/launch", true, false)]
    [Arguments("/events/staff", false, true)]
    [Arguments(Everyone, true, false)]
    public async Task Should_Disconnect_Unless_The_Application_Or_The_Host_Says_Otherwise(string route, bool option, bool expected)
    {
        await using var app = await Application.Start(builder => builder.Services.Configure<SignalREventsOptions>(options => options.CloseOnAuthenticationExpiration = option));

        var negotiation = app.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>()
                             .Endpoints.OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
                             .Single(endpoint => endpoint.RoutePattern.RawText == $"{route}/negotiate");

        await negotiation.Metadata.GetMetadata<HttpConnectionDispatcherOptions>()!.CloseOnAuthenticationExpiration.Should().BeEqualTo(expected);
    }

    [Test]
    [Arguments(Crew, "tourist", false, true)]
    [Arguments(Crew, "tourist", true, false)]
    [Arguments(Everyone, null, false, true)]
    [Arguments(Everyone, "tourist", true, true)]
    public async Task Should_Keep_The_Others_Connected(string route, string? role, bool expires, bool option)
    {
        await using var app = await Application.Start(
            builder =>
            {
                builder.Services.Configure<SignalREventsOptions>(options => options.CloseOnAuthenticationExpiration = option);
                Scan.Add(builder);
            },
            app =>
            {
                app.MapHub<OwnHub>(Own, options => options.CloseOnAuthenticationExpiration = true);
                Scan.Map(app);
            }
        );
        await using var scan = await Scan.Hold(app);
        await using var client = new Listener(app.Client(route, role, expires: expires ? DateTimeOffset.UtcNow.AddMinutes(-1) : null), ["RocketLaunched", "countdown.held"]);
        await client.Connection.Connect();

        // The connection of a hub of the application's own is closed, so SignalR does look for clients whose sign-in has expired.
        await using var closed = app.Client(Own, "tourist", expires: DateTimeOffset.UtcNow.AddMinutes(-1));
        var closing = Closed(closed);
        await closed.StartAsync(Cancellation);
        scan.GoOn();
        await closing.WaitAsync(Wait.Limit, Cancellation);
        await scan.Completed();

        await client.Connection.State.Should().BeEqualTo(HubConnectionState.Connected);
        await app.Push(new RocketLaunched(Guid.NewGuid(), "39A", LaunchWindow.Primary));
        await app.Push(new CountdownHeld("weather"));
        await ( await client.Next() ).Method.Should().BeEqualTo(route == Everyone ? "countdown.held" : "RocketLaunched");
    }

    [Test]
    [Arguments(HttpTransportType.WebSockets)]
    [Arguments(HttpTransportType.ServerSentEvents)]
    [Arguments(HttpTransportType.LongPolling)]
    public async Task Should_Refuse_A_Client_Over_A_Limit(HttpTransportType transport)
    {
        await using var app = await Application.Start(builder => builder.Services.Configure<SignalREventsOptions>(options => (options.MaxConnectionsPerUser, options.MaxConnections) = (2, 4)));
        var first = app.Client(Crew, "tourist", transport, user: "ada");
        await first.Connect();
        await using var second = app.Client("/events/staff", "engineer", transport, user: "ada");
        await second.Connect();

        await Refused(app, "ada", transport, HttpStatusCode.TooManyRequests);
        // Without an ID they count for all.
        await using var third = app.Client(Everyone, transport: transport);
        await third.Connect();
        await using var fourth = app.Client(Crew, "tourist", transport);
        await fourth.Connect();
        await Refused(app, "grace", transport, HttpStatusCode.ServiceUnavailable);

        await first.DisposeAsync();
        await Wait.Until(() => Connects(app, "ada", transport), Cancellation);
    }

    // It counts for as long as it polls, and for as long after that as SignalR waits for it.
    [Test]
    [Arguments(null, 15)]
    [Arguments(40, 40)]
    public async Task Should_Forget_A_Client_That_Stops_Polling(int? disconnectTimeout, int seconds)
    {
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var app = await Application.Start(
            builder =>
            {
                builder.Services.AddSingleton<TimeProvider>(time);
                builder.Services.Configure<SignalREventsOptions>(options => options.MaxConnections = 1);
                if (disconnectTimeout is { } timeout) builder.Services.Configure<ConnectionOptions>(options => options.DisconnectTimeout = TimeSpan.FromSeconds(timeout));
            }
        );
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Role", "tourist");
        using var negotiated = await client.PostAsync(new Uri($"{Crew}/negotiate?negotiateVersion=1", UriKind.Relative), null, Cancellation);
        using var json = System.Text.Json.JsonDocument.Parse(await negotiated.Content.ReadAsStringAsync(Cancellation));
        var poll = new Uri($"{Crew}?id={json.RootElement.GetProperty("connectionToken").GetString()}", UriKind.Relative);
        using var polled = await client.GetAsync(poll, Cancellation);

        await polled.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        time.Advance(TimeSpan.FromSeconds(seconds - 1));
        await Refused(app, "ada", HttpTransportType.LongPolling, HttpStatusCode.ServiceUnavailable);
        time.Advance(TimeSpan.FromSeconds(1));
        await using var next = app.Client(Crew, "tourist", user: "ada");
        await next.StartAsync(Cancellation);
    }

    // Its place is given back when it says that it leaves, and not a second time when the poll that was open ends.
    [Test]
    public async Task Should_Give_The_Place_Of_A_Client_Back_Once_When_It_Leaves_While_It_Polls()
    {
        var polls = 0;
        var polling = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var app = await Application.Start(
            builder => builder.Services.Configure<SignalREventsOptions>(options => options.MaxConnections = 1),
            app => app.Use(
                async (context, next) =>
                {
                    var isSecondPoll = HttpMethods.IsGet(context.Request.Method) && Interlocked.Increment(ref polls) == 2;
                    var running = next(context);
                    // It has its place by the time it waits for something to send.
                    if (isSecondPoll && !running.IsCompleted) polling.TrySetResult();
                    await running;
                }
            )
        );
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Role", "tourist");
        using var negotiated = await client.PostAsync(new Uri($"{Crew}/negotiate?negotiateVersion=1", UriKind.Relative), null, Cancellation);
        using var json = System.Text.Json.JsonDocument.Parse(await negotiated.Content.ReadAsStringAsync(Cancellation));
        var connection = new Uri($"{Crew}?id={json.RootElement.GetProperty("connectionToken").GetString()}", UriKind.Relative);
        // The first poll is answered at once, and the next one waits for something to send.
        using var first = await client.GetAsync(connection, Cancellation);
        await first.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        var open = client.GetAsync(connection, Cancellation);
        await polling.Task.WaitAsync(Wait.Limit, Cancellation);

        using var left = await client.DeleteAsync(connection, Cancellation);
        using var last = await open.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);

        await left.StatusCode.Should().BeEqualTo(HttpStatusCode.Accepted);
        await using var next = app.Client(Crew, "tourist", user: "ada");
        await next.StartAsync(Cancellation);
        await Refused(app, "grace", HttpTransportType.WebSockets, HttpStatusCode.ServiceUnavailable);
    }

    // SignalR refuses each of these requests and keeps the connection, so its place must stay taken.
    [Test]
    [Arguments(Crew, "text/event-stream", HttpStatusCode.BadRequest)]
    [Arguments("/events/staff", null, HttpStatusCode.NotFound)]
    public async Task Should_Count_A_Client_That_Polls_And_Asks_For_Something_Else(string route, string? accept, HttpStatusCode refused)
    {
        await using var app = await Application.Start(builder => builder.Services.Configure<SignalREventsOptions>(options => options.MaxConnections = 1));
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Role", "engineer");
        using var negotiated = await client.PostAsync(new Uri($"{Crew}/negotiate?negotiateVersion=1", UriKind.Relative), null, Cancellation);
        using var json = System.Text.Json.JsonDocument.Parse(await negotiated.Content.ReadAsStringAsync(Cancellation));
        var id = json.RootElement.GetProperty("connectionToken").GetString();
        using var polled = await client.GetAsync(new Uri($"{Crew}?id={id}", UriKind.Relative), Cancellation);
        await polled.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);

        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"{route}?id={id}", UriKind.Relative));
        if (accept is { }) request.Headers.Accept.ParseAdd(accept);
        using var other = await client.SendAsync(request, Cancellation);

        // The hub that doesn't know the ID isn't even asked, as there is no place for another connection.
        await ( other.StatusCode == refused || other.StatusCode == HttpStatusCode.ServiceUnavailable ).Should().BeTrue();
        await Refused(app, "ada", HttpTransportType.LongPolling, HttpStatusCode.ServiceUnavailable);
    }

    [Test]
    public async Task Should_Have_No_Limit_When_It_Is_Turned_Off()
    {
        await using var app = await Application.Start(builder => builder.Services.Configure<SignalREventsOptions>(options => (options.MaxConnections, options.MaxConnectionsPerUser) = (null, null)));
        List<HubConnection> clients = [];

        for (var i = 0; i < 101; i++)
        {
            clients.Add(app.Client(Crew, "tourist", user: "ada"));
            await clients[i].StartAsync(Cancellation);
        }

        await clients.All(client => client.State == HubConnectionState.Connected).Should().BeTrue();
        foreach (var client in clients) await client.DisposeAsync();
    }

    // It has asked for no ID first, so only its one request says that it is there.
    [Test]
    public async Task Should_Count_A_Client_That_Does_Not_Negotiate()
    {
        await using var app = await Application.Start(builder => builder.Services.Configure<SignalREventsOptions>(options => options.MaxConnections = 1));
        var sockets = app.GetTestServer().CreateWebSocketClient();
        sockets.ConfigureRequest = request => request.Headers["X-Role"] = "tourist";
        using (await sockets.ConnectAsync(new(app.GetTestServer().BaseAddress, Crew), Cancellation))
        {
            await Refused(app, "ada", HttpTransportType.WebSockets, HttpStatusCode.ServiceUnavailable);
            await Assert.That(() => sockets.ConnectAsync(new(app.GetTestServer().BaseAddress, Crew), Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("503");
        }

        await Wait.Until(() => Connects(app, "ada", HttpTransportType.WebSockets), Cancellation);
    }

    // Nothing but the request for the socket itself can tell it to sign in again.
    [Test]
    public async Task Should_Refuse_An_Expired_Client_That_Does_Not_Negotiate()
    {
        await using var app = await Application.Start();
        var sockets = app.GetTestServer().CreateWebSocketClient();
        sockets.ConfigureRequest = request => (request.Headers["X-Role"], request.Headers["X-Expires"]) = ("tourist", DateTimeOffset.UtcNow.AddMinutes(-1).ToString("O"));

        await Assert.That(() => sockets.ConnectAsync(new(app.GetTestServer().BaseAddress, Crew), Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("401");
    }

    // A client that isn't signed in has nothing that expires, whether or not a middleware replaced its user.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Connect_Anonymous_Clients_To_A_Host_For_Everyone_That_Disconnects_Expired_Ones(bool replacesUser)
    {
        await using var app = await Application.Start(map: app => { if (replacesUser) Application.ReplaceUser(app, beforeAuthorization: false); });
        // As the host's own ConfigureConnections can say.
        foreach (var endpoint in app.Services.GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints.OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>())
        {
            if (endpoint.RoutePattern.RawText?.StartsWith(Everyone, StringComparison.Ordinal) == true && endpoint.Metadata.GetMetadata<HttpConnectionDispatcherOptions>() is { } options) options.CloseOnAuthenticationExpiration = true;
        }

        await using var anonymous = await app.Connect(Everyone, null, "countdown.held");
        await app.Push(new CountdownHeld("weather"));
        await ( await anonymous.Next() ).Method.Should().BeEqualTo("countdown.held");

        await using var expired = app.Client(Everyone, "tourist", expires: DateTimeOffset.UtcNow.AddMinutes(-1));
        await ( await Assert.That(() => expired.StartAsync(Cancellation)).Throws<HttpRequestException>() )!.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
    }

    // The hub LaunchPad generates is nested in its event host, whose name it goes by. One that is in no class has only its own.
    [Test]
    [NotInParallel]
    public async Task Should_Know_A_Hub_That_Is_In_No_Event_Host_By_Its_Own_Name()
    {
        using var metrics = new EventMetrics();
        await using var app = await Application.Start(
            builder => SignalREventHost.AddHub<StandaloneHub>(builder.Services),
            app => SignalREventHost.MapHub<StandaloneHub>(app, "/standalone", new(nameof(StandaloneHub), []), static _ => { })
        );
        await using var client = await app.Connect("/standalone", null, "countdown.held");

        await metrics.Now("launchpad.events.clients").Should().BeEquivalentTo([$"{typeof(StandaloneHub)} signalr: 1"]);
        await SignalRPusherTests.Pusher<StandaloneHub, CountdownHeld>(app).PushAsync(new PublishedEvent<CountdownHeld> { Id = "1", Time = DateTimeOffset.UtcNow, Event = new("weather") }, Cancellation);
        await ( await client.Next() ).Event.GetProperty("reason").GetString().Should().BeEqualTo("weather");
    }

    [Test]
    public async Task Should_Have_Limits_By_Default()
    {
        var options = new SignalREventsOptions();

        await options.MaxConnectionsPerUser.Should().BeEqualTo(100);
        await options.MaxConnections.Should().BeEqualTo(10_000);
        await options.CloseOnAuthenticationExpiration.Should().BeTrue();
        await Assert.That(() => options.MaxConnections = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => options.MaxConnectionsPerUser = 0).Throws<ArgumentOutOfRangeException>();
    }

    // Whatever its transport is, and also when it goes without a word.
    [Test]
    [NotInParallel]
    [Arguments(HttpTransportType.WebSockets)]
    [Arguments(HttpTransportType.ServerSentEvents)]
    [Arguments(HttpTransportType.LongPolling)]
    public async Task Should_Say_How_Many_Clients_Each_Host_Has(HttpTransportType transport)
    {
        const string clients = "launchpad.events.clients";
        using var metrics = new EventMetrics();
        await using var app = await Application.Start();
        await using var first = app.Client(Crew, "tourist", transport);
        await using var second = app.Client(Crew, "tourist", transport);
        await using var other = app.Client(Everyone, transport: transport);
        await Task.WhenAll(first.Connect(), second.Connect(), other.Connect());

        await metrics.Now(clients).Should().BeEquivalentTo([$"{typeof(CrewEvents)} signalr: 2", $"{typeof(PublicEvents)} signalr: 1"]);

        await Task.WhenAll(first.StopAsync(Cancellation), other.StopAsync(Cancellation));
        // The server hears of it a moment later.
        await Wait.Until(() => metrics.Now(clients).SequenceEqual([$"{typeof(CrewEvents)} signalr: 1", $"{typeof(PublicEvents)} signalr: 0"]), Cancellation);
    }

    // LaunchPad's clock, for a sign-in that has expired by the real one, which SignalR goes by, and by this one has not: the client can connect, and is
    // closed as soon as SignalR looks.
    private static FakeTimeProvider Behind() => new(DateTimeOffset.UtcNow.AddHours(-1));

    private static void AddClock(WebApplicationBuilder builder, TimeProvider time)
    {
        builder.Services.AddSingleton(time);
        Scan.Add(builder);
    }

    private static Task Closed(HubConnection connection)
    {
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        return closed.Task;
    }

    private static async Task Refused(WebApplication app, string user, HttpTransportType transport, HttpStatusCode expected)
    {
        await using var connection = app.Client(Crew, "tourist", transport, user: user);
        await ( await Assert.That(() => connection.StartAsync(Cancellation)).Throws<HttpRequestException>() )!.StatusCode.Should().BeEqualTo(expected);
    }

    // The server hears of a client that left a moment later.
    private static async Task<bool> Connects(WebApplication app, string user, HttpTransportType transport)
    {
        await using var connection = app.Client(Crew, "tourist", transport, user: user);
        try
        {
            await connection.StartAsync(Cancellation);
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    /// <summary>A hub of the application's own, whose settings are its own too.</summary>
    private sealed class OwnHub : Hub;
}

/// <summary>A hub that is in no other class.</summary>
internal sealed class StandaloneHub : Hub;
