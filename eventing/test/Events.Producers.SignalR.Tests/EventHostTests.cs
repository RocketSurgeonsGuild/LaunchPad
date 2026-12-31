using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Events.Producers.ServerSentEvents.Tests.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.SignalR.Tests;

/// <summary>
///     An application that lists its events on event hosts over SignalR and maps them calls the method named after each event it publishes on
///     the clients that are connected to a host that lists it, and lets a client connect only when it passes the host's authorization.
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
    [Arguments(HttpTransportType.WebSockets)]
    [Arguments(HttpTransportType.ServerSentEvents)]
    [Arguments(HttpTransportType.LongPolling)]
    public async Task Should_Call_The_Clients_Method_Named_After_A_Published_Event(HttpTransportType transport)
    {
        await using var app = await Application.Start();
        await using var client = await app.Connect("/events/launch", "director", transport, "RocketLaunched");
        var before = DateTimeOffset.UtcNow;

        await app.Publish(_launched);

        var received = await client.Next();
        await received.Event.GetRawText().Should().BeEqualTo("""{"rocketId":"0198f3a0-0000-7000-8000-000000000001","pad":"39A","window":"backup"}""");
        await received.Attributes.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(["id", "type", "time", "traceparent"]);
        await received.Attributes.GetProperty("id").GetGuid().Version.Should().BeEqualTo(7);
        await received.Attributes.GetProperty("type").GetString().Should().BeEqualTo("RocketLaunched");
        await received.Attributes.GetProperty("time").GetDateTimeOffset().Should().BeBetween(before, DateTimeOffset.UtcNow);
        await ActivityContext.TryParse(received.Attributes.GetProperty("traceparent").GetString(), null, out _).Should().BeTrue();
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
        await using var connection = app.Client(route, role);

        if (expected == HttpStatusCode.OK)
        {
            await connection.StartAsync(Cancellation);
            await connection.State.Should().BeEqualTo(HubConnectionState.Connected);
            return;
        }

        var refused = await Assert.That(async () => await connection.StartAsync(Cancellation)).Throws<HttpRequestException>();
        await refused!.StatusCode.Should().BeEqualTo(expected);

        // A client that doesn't negotiate first gets no further.
        using var http = app.GetTestClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(route, UriKind.Relative));
        if (role is { }) request.Headers.Add("X-Role", role);
        using var response = await http.SendAsync(request, Cancellation);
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

        foreach (var route in new[] { "/grouped/events/crew", "/direct/events/crew" })
        {
            await using var connection = app.Client(route, role);
            if (expected == HttpStatusCode.OK)
            {
                await connection.StartAsync(Cancellation);
                continue;
            }

            var refused = await Assert.That(async () => await connection.StartAsync(Cancellation)).Throws<HttpRequestException>();
            await refused!.StatusCode.Should().BeEqualTo(expected);
        }
    }

    [Test]
    public async Task Should_Send_Each_Host_Only_The_Events_It_Lists()
    {
        await using var app = await Application.Start();
        string[] every = ["RocketLaunched", "RocketsRetired", "countdown.held", "MissionOutcome"];
        await using var launch = await app.Connect("/events/launch", "director", every);
        await using var crew = await app.Connect("/events/crew", "tourist", every);
        await using var everyone = await app.Connect("/live/countdown", null, every);

        await app.Publish(new Rockets.Retired(_launched.RocketId));
        await app.Publish(_launched);
        await app.Publish(new CountdownHeld("weather"));

        // A client gets events in order, so what comes first says what was not sent before it.
        var toLaunch = await launch.Next();
        var retired = await crew.Next();
        var toCrew = await crew.Next();
        await toLaunch.Method.Should().BeEqualTo("RocketLaunched");
        await retired.Method.Should().BeEqualTo("RocketsRetired");
        await toCrew.Method.Should().BeEqualTo("RocketLaunched");
        await ( await everyone.Next() ).Method.Should().BeEqualTo("countdown.held");
        // One publish has one ID, whatever host carries it.
        await toCrew.Attributes.GetProperty("id").GetString().Should().BeEqualTo(toLaunch.Attributes.GetProperty("id").GetString());
        await retired.Attributes.GetProperty("id").GetString().Should().NotBeEqualTo(toCrew.Attributes.GetProperty("id").GetString());
    }

    [Test]
    public async Task Should_Send_The_Same_Event_Over_Every_Transport()
    {
        await using var app = await Application.Start();
        await using var client = await app.Connect("/live/countdown", null, "countdown.held");
        using var http = app.GetTestClient();
        await using var stream = await http.GetStreamAsync(new Uri("/stream/countdown", UriKind.Relative), Cancellation);
        await using var streamed = SseParser.Create(stream).EnumerateAsync(Cancellation).GetAsyncEnumerator(Cancellation);

        await app.Publish(new CountdownHeld("weather"));

        var received = await client.Next();
        await streamed.MoveNextAsync();
        await received.Event.GetRawText().Should().BeEqualTo(streamed.Current.Data);
        await received.Attributes.GetProperty("id").GetString().Should().BeEqualTo(streamed.Current.EventId);
    }

    // A union is published and listed as the union, and written as its case.
    [Test]
    public async Task Should_Send_A_Union()
    {
        await using var app = await Application.Start();
        await using var client = await app.Connect("/events/launch", "director", "MissionOutcome");

        await app.Publish<MissionOutcome>(new Landed("LZ-1"));
        await app.Publish<MissionOutcome>(new Lost("T+72"));

        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"site":"LZ-1"}""");
        await ( await client.Next() ).Event.GetRawText().Should().BeEqualTo("""{"lastContact":"T+72"}""");
    }

    // The hub has no methods, and those it has from its base class are not callable.
    [Test]
    [Arguments("RocketLaunched")]
    [Arguments("SendAsync")]
    [Arguments("OnConnectedAsync")]
    [Arguments("Dispose")]
    public async Task Should_Not_Let_A_Client_Call_The_Server(string method)
    {
        await using var app = await Application.Start();
        await using var client = await app.Connect("/live/countdown", null, "countdown.held");

        await Assert.That(async () => await client.Connection.InvokeAsync(method, Cancellation)).Throws<HubException>();

        // And it still gets events.
        await app.Publish(new CountdownHeld("weather"));
        await ( await client.Next() ).Method.Should().BeEqualTo("countdown.held");
    }

    // The request of a caller, the publish it makes and the send of the event host are one trace, which the client can continue.
    [Test]
    [NotInParallel(nameof(Should_Trace_An_Event_From_The_Request_To_The_Client))]
    public async Task Should_Trace_An_Event_From_The_Request_To_The_Client()
    {
        using var spans = new Spans("Microsoft.AspNetCore", EventsInstrumentation.Name);
        await using var app = await Application.Start(
            map: app => app.MapPost("/hold", static (HttpContext context) => context.RequestServices.GetRequiredService<IEventPublisher>().PublishAsync(new CountdownHeld("weather")).AsTask())
        );
        await using var client = await app.Connect("/live/countdown", null, "countdown.held");
        var trace = ActivityTraceId.CreateRandom();
        var caller = ActivitySpanId.CreateRandom();

        using (var http = app.GetTestClient())
        using (var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/hold", UriKind.Relative)))
        {
            request.Headers.Add("traceparent", $"00-{trace}-{caller}-01");
            using var response = await http.SendAsync(request, Cancellation);
            response.EnsureSuccessStatusCode();
        }

        var attributes = ( await client.Next() ).Attributes;
        await ActivityContext.TryParse(attributes.GetProperty("traceparent").GetString(), null, out var received).Should().BeTrue();
        // The server ends its span after the client has its answer.
        await spans.Ended(trace, 5);
        var server = spans.Of(trace).Single(z => z.Kind == ActivityKind.Server);
        var publish = spans.Of(trace).Single(z => z.Kind == ActivityKind.Producer);
        // One for each host that lists the event, over either transport.
        var sends = spans.Of(trace).Where(z => z.Kind == ActivityKind.Client).ToArray();
        await sends.Select(z => $"{z.GetTagItem("messaging.system")} {z.GetTagItem("messaging.destination.name")}")
                   .Should()
                   .BeEquivalentTo(["signalr PublicEvents", "signalr StaffEvents", "server_sent_events CountdownEvents"]);
        await server.ParentSpanId.Should().BeEqualTo(caller);
        await publish.ParentSpanId.Should().BeEqualTo(server.SpanId);
        await sends.Should().All(z => z.ParentSpanId == publish.SpanId);
        await received.TraceId.Should().BeEqualTo(trace);
        await received.SpanId.Should().BeEqualTo(publish.SpanId);
        await publish.DisplayName.Should().BeEqualTo("publish CountdownHeld");
        await sends.Should().All(z => z.DisplayName == "send countdown.held" && z.GetTagItem("messaging.message.id") as string == attributes.GetProperty("id").GetString());
    }

    // The audience and version are of the event on one host. A client negotiates on an endpoint of its own, which describes nothing.
    [Test]
    public async Task Should_Describe_The_Events_Of_Each_Host_Once()
    {
        await using var app = await Application.Start();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().Where(e => e.Metadata.GetMetadata<HubMetadata>() is { });
        var hosts = endpoints.Where(e => e.Metadata.GetMetadata<EventHostMetadata>() is { })
                             .Select(e => (e.RoutePattern.RawText, e.DisplayName, Host: e.Metadata.GetMetadata<EventHostMetadata>()!))
                             .Select(e => $"{e.RawText} {e.DisplayName}: {string.Join(", ", e.Host.Events.Select(l => $"{l.Name} {l.EventType.Name} {l.DocumentName}"))}");

        await hosts.Should().BeEquivalentTo(
            [
                "/events/launch LaunchEvents (SignalR): RocketLaunched RocketLaunched public-v2, MissionOutcome MissionOutcome internal",
                "/events/crew CrewEvents (SignalR): RocketLaunched RocketLaunched private, RocketsRetired Retired internal",
                "/live/countdown PublicEvents (SignalR): countdown.held CountdownHeld internal",
                "/events/staff StaffEvents (SignalR): countdown.held CountdownHeld internal",
            ]
        );
    }

    // What the AsyncAPI documents are written from. They take the route from the endpoint that carries the description that is registered.
    [Test]
    public async Task Should_Describe_The_Hub_And_Its_Events()
    {
        await using var app = await Application.Start();
        var host = app.Services.GetServices<EventHostMetadata>().Single(h => h.Name == "PublicEvents");
        var mapped = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.Select(e => e.Metadata.GetMetadata<EventHostMetadata>()).OfType<EventHostMetadata>();

        await mapped.Count(h => ReferenceEquals(h, host)).Should().BeEqualTo(1);
        await host.Protocol.Should().BeEqualTo("wss");
        await host.Route.Should().BeEqualTo("/live/countdown");
        await host.AddressBindingsFactory!(app.Services).Should().BeEqualTo("""{"x-signalr":{"protocols":["json"]}}""");
        await host.Events.Single().MessageBindings.Should().BeEqualTo("""{"x-signalr":{"method":"countdown.held","arguments":["payload","headers"]}}""");
    }

    // The schema is written by the generator, and the argument by the package.
    [Test]
    public async Task Should_Describe_The_Second_Argument_As_It_Is()
    {
        await using var app = await Application.Start();
        await using var client = await app.Connect("/live/countdown", null, "countdown.held");
        var listing = app.Services.GetServices<EventHostMetadata>().Single(h => h.Name == "PublicEvents").Events.Single();
        using var schema = JsonDocument.Parse(listing.Headers!);
        var properties = schema.RootElement.GetProperty("properties");

        await app.Publish(new CountdownHeld("weather"));

        var received = ( await client.Next() ).Attributes;
        await received.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(properties.EnumerateObject().Select(p => p.Name));
        await received.EnumerateObject().Should().All(p => p.Value.ValueKind == JsonValueKind.String && properties.GetProperty(p.Name).GetProperty("type").GetString() == "string");
        await received.GetProperty("type").GetString().Should().BeEqualTo(properties.GetProperty("type").GetProperty("const").GetString());
        // There is no trace to name when nothing listens.
        await schema.RootElement.GetProperty("required").EnumerateArray().Select(z => z.GetString()!).Should().BeEquivalentTo(["id", "type", "time"]);
    }

    [Test]
    public async Task Should_Let_The_Host_Configure_Its_Hub()
    {
        await using var app = await Application.Start();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToArray();

        await endpoints.Where(e => e.Metadata.GetMetadata<string>() == "customised").Select(e => e.RoutePattern.RawText!).Should().BeEquivalentTo(["/live/countdown", "/live/countdown/negotiate"]);
        await endpoints.Where(e => e.Metadata.GetMetadata<HttpConnectionDispatcherOptions>()?.TransportSendTimeout == TimeSpan.FromSeconds(5))
                       .Select(e => e.RoutePattern.RawText!)
                       .Should()
                       .BeEquivalentTo(["/live/countdown/negotiate"]);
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

    // Listeners are the process's, so a test looks only at the spans of its own trace.
    private sealed class Spans : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _ended = new();
        private readonly ActivityListener _listener;

        public Spans(params string[] sources)
        {
            _listener = new()
            {
                ShouldListenTo = z => sources.Contains(z.Name),
                Sample = static (ref _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _ended.Enqueue,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public IEnumerable<Activity> Of(ActivityTraceId trace) => _ended.Where(z => z.TraceId == trace);

        public async Task Ended(ActivityTraceId trace, int count)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            while (Of(trace).Count() < count) await Task.Delay(10, timeout.Token);
        }

        public void Dispose() => _listener.Dispose();
    }
}
