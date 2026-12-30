using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Channels;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.SignalR.Tests;

/// <summary>An application with every event host, wired by its joints alone, whose clients say who they are in a header.</summary>
internal static class Application
{
    public const string Scheme = "Header";
    public const string LaunchControl = "launch-control";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<WebApplication> Start(Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthentication(Scheme).AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>(Scheme, null);
        // Authentication brings data protection, whose keys would be the developer's own.
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthorizationBuilder().AddPolicy(LaunchControl, policy => policy.RequireRole("director"));
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        app.MapLaunchEvents();
        app.MapCrewEvents();
        app.MapPublicEvents();
        app.MapStaffEvents();
        app.MapCountdownEvents();
        app.MapOpenApi();
        map?.Invoke(app);
        await app.StartAsync(Cancellation);
        return app;
    }

    /// <summary>
    ///     Puts another user in the context, as a middleware that adds claims does. ASP.NET Core calls it after authorization, or between
    ///     authentication and authorization where the application says so.
    /// </summary>
    public static void ReplaceUser(WebApplication app, bool beforeAuthorization)
    {
        if (beforeAuthorization) app.UseAuthentication();
        app.Use(
            (context, next) =>
            {
                context.User = new(context.User.Identities.Select(identity => new ClaimsIdentity(identity, [new("tenant", "guild")])));
                return next(context);
            }
        );
        if (beforeAuthorization) app.UseAuthorization();
    }

    /// <summary>A SignalR client of an event host that is not connected yet, anonymous or as a user with a role.</summary>
    public static HubConnection Client(this WebApplication app, string route, string? role = null, HttpTransportType transport = HttpTransportType.WebSockets, Action<IHubConnectionBuilder>? configure = null, string? user = null, DateTimeOffset? expires = null)
    {
        Dictionary<string, string> headers = [];
        if (role is { }) headers.Add("X-Role", role);
        if (user is { }) headers.Add("X-User", user);
        if (expires is { } time) headers.Add("X-Expires", time.ToString("O"));
        var server = app.GetTestServer();
        var builder = new HubConnectionBuilder().WithUrl(
            new Uri(server.BaseAddress, route),
            transport,
            options =>
            {
                foreach (var (name, value) in headers) options.Headers.Add(name, value);
                options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var client = server.CreateWebSocketClient();
                    client.ConfigureRequest = request =>
                    {
                        foreach (var (name, value) in headers) request.Headers[name] = value;
                    };
                    return await client.ConnectAsync(context.Uri, cancellationToken);
                };
            }
        );
        configure?.Invoke(builder);
        return builder.Build();
    }

    /// <summary>
    ///     Connects a client, and returns once the hub sends it events. StartAsync returns with the answer to the handshake, which the server gives
    ///     before the client is one of the hub's: an event sent in between does not reach it. The server reads what a client sends only after that,
    ///     so the answer to a call says it is, here the error that there is no such method.
    /// </summary>
    public static async Task Connect(this HubConnection connection)
    {
        await connection.StartAsync(Cancellation);
        await Assert.That(async () => await connection.InvokeAsync("None", Cancellation)).Throws<HubException>();
    }

    /// <summary>Connects to an event host and listens to events by their names.</summary>
    public static async Task<Listener> Connect(this WebApplication app, string route, string? role, HttpTransportType transport, params string[] events)
    {
        var listener = new Listener(app.Client(route, role, transport), events);
        await listener.Connection.Connect();
        return listener;
    }

    public static Task<Listener> Connect(this WebApplication app, string route, string? role, params string[] events) => app.Connect(route, role, HttpTransportType.WebSockets, events);

    /// <summary>Publishes an event as an application does, from a scope.</summary>
    public static async Task Publish<TEvent>(this WebApplication app, TEvent @event)
        where TEvent : notnull
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IEventPublisher>().PublishAsync(@event, cancellationToken: Cancellation);
    }

    private sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers["X-Role"] is not [{ } role]) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new(ClaimTypes.Name, "someone"), new(ClaimTypes.Role, role)], Scheme.Name);
            if (Request.Headers["X-User"] is [{ } user]) identity.AddClaim(new("sub", user));
            var properties = new AuthenticationProperties();
            // It lets in who has expired already, as a bearer handler does for a few minutes.
            if (Request.Headers["X-Expires"] is [{ } expires]) properties.ExpiresUtc = DateTimeOffset.Parse(expires, CultureInfo.InvariantCulture);
            return Task.FromResult(AuthenticateResult.Success(new(new(identity), properties, Scheme.Name)));
        }
    }
}

/// <summary>A call of a client's method: its name and its two arguments.</summary>
internal sealed record Received(string Method, JsonElement Event, JsonElement Attributes);

/// <summary>A connected client, which queues every call of the methods it has.</summary>
internal sealed class Listener : IAsyncDisposable
{
    private readonly Channel<Received> _received = Channel.CreateUnbounded<Received>();

    public Listener(HubConnection connection, IEnumerable<string> methods)
    {
        Connection = connection;
        foreach (var method in methods) connection.On<JsonElement, JsonElement>(method, (@event, attributes) => _received.Writer.TryWrite(new(method, @event, attributes)));
    }

    public HubConnection Connection { get; }

    /// <summary>The next event the client gets.</summary>
    public async Task<Received> Next() => await _received.Reader.ReadAsync(TestContext.Current!.Execution.CancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(30));

    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
