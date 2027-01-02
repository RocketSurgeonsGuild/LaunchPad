using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Security.Claims;
using System.Text.Json;

using Microsoft.AspNetCore.Http.Connections.Client;
using Microsoft.AspNetCore.SignalR.Client;

using Showcase.Dashboard.Identity;

namespace Showcase.Dashboard.Telemetry;

/// <summary>How the dashboard listens to the control room.</summary>
internal enum TelemetryTransport
{
    /// <summary>The hub at /events/telemetry-hub: positions, and each change of a flight.</summary>
    SignalR,

    /// <summary>The stream at /events/telemetry-stream: positions only.</summary>
    ServerSentEvents,
}

/// <summary>
///     What the control room pushes, for one Blazor session: the dashboard connects to the control room as the session's user, over SignalR or
///     server-sent events, and the page shows what arrives. The browser never talks to the control room.
/// </summary>
/// <remarks>
///     The events are the records the build generates from the control room's AsyncAPI document. On both transports an event has the name it
///     has in that document: the hub calls the client's method of that name, and the stream's <c>event:</c> field says it.
/// </remarks>
internal sealed partial class TelemetryFeed(
    IHttpClientFactory clients,
    IConfiguration configuration,
    UserTokens tokens,
    ILogger<TelemetryFeed> logger
) : IAsyncDisposable
{
    /// <summary>The name of the <see cref="HttpClient" /> that reads the stream.</summary>
    public const string StreamClient = "control-room-stream";

    private const string PositionEvent = "control-room.rocket-position";
    private const string FlightEvent = "control-room.flight-changed";

    private CancellationTokenSource? _stopping;
    private HubConnection? _hub;
    private Task? _reading;

    /// <summary>A rocket, a booster or a payload is somewhere new.</summary>
    public event Action<RocketPosition>? PositionReceived;

    /// <summary>A flight has changed. Only the hub says so.</summary>
    public event Action<FlightChanged>? FlightChanged;

    /// <summary>Connected, connecting or not, for the page to say.</summary>
    public event Action<string>? StateChanged;

    /// <summary>What is being listened to, or <see langword="null" /> when nothing is.</summary>
    public TelemetryTransport? Transport { get; private set; }

    /// <summary>Listens over <paramref name="transport" /> as <paramref name="user" />, in place of whatever was listened to.</summary>
    public async Task StartAsync(TelemetryTransport transport, ClaimsPrincipal user)
    {
        await StopAsync();
        Transport = transport;
        _stopping = new();
        StateChanged?.Invoke("Connecting");
        try
        {
            if (transport == TelemetryTransport.SignalR) await StartHubAsync(user, _stopping.Token);
            else _reading = ReadStreamAsync(user, _stopping.Token);
        }
        // Whatever keeps the hub from starting (no answer, an answer that isn't a hub's, a refusal) is said on the page, and never ends it.
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or OperationCanceledException or IOException or InvalidDataException)
        {
            LogFailed(logger, exception, transport);
            StateChanged?.Invoke("The control room can't be reached");
        }
    }

    public async Task StopAsync()
    {
        Transport = null;
        if (_stopping is { } stopping) await stopping.CancelAsync();
        if (_hub is { } hub)
        {
            _hub = null;
            await hub.DisposeAsync();
        }

        if (_reading is { } reading)
        {
            _reading = null;
            await reading.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping?.Dispose();
        _stopping = null;
    }

    public async ValueTask DisposeAsync() => await StopAsync();

    private async Task StartHubAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var hub = new HubConnectionBuilder()
                 .WithUrl(new Uri(ControlRoomAddress(), "/events/telemetry-hub"), options => SendTokenOf(options, user))
                  // The arguments are read through the JSON context, as everything else is.
                 .AddJsonProtocol(static options => options.PayloadSerializerOptions.TypeInfoResolverChain.Insert(0, DashboardJsonContext.Default))
                 .WithAutomaticReconnect()
                 .Build();
        // The second argument is the event's CloudEvents attributes (its ID, type, time and trace), which the page has no use for.
        hub.On<RocketPosition, JsonElement>(PositionEvent, (position, _) => PositionReceived?.Invoke(position));
        hub.On<FlightChanged, JsonElement>(FlightEvent, (change, _) => FlightChanged?.Invoke(change));
        hub.Reconnecting += _ => Say("Reconnecting");
        hub.Reconnected += _ => Say("Connected over SignalR");
        hub.Closed += _ => Say("Disconnected");
        _hub = hub;
        await hub.StartAsync(cancellationToken);
        StateChanged?.Invoke("Connected over SignalR");

        Task Say(string state)
        {
            StateChanged?.Invoke(state);
            return Task.CompletedTask;
        }
    }

    private void SendTokenOf(HttpConnectionOptions options, ClaimsPrincipal user) =>
        options.AccessTokenProvider = async () => await tokens.GetAsync(user, CancellationToken.None);

    // .NET reads server-sent events by itself (System.Net.ServerSentEvents). A stream that ends is opened again.
    private async Task ReadStreamAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "/events/telemetry-stream");
                request.Headers.Accept.Add(new("text/event-stream"));
                if (await tokens.GetAsync(user, cancellationToken) is { Length: > 0 } token) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using var client = clients.CreateClient(StreamClient);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                response.EnsureSuccessStatusCode();
                StateChanged?.Invoke("Connected over server-sent events");
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                await foreach (var item in SseParser.Create(stream).EnumerateAsync(cancellationToken))
                {
                    if (item.EventType == PositionEvent && JsonSerializer.Deserialize(item.Data, DashboardJsonContext.Default.RocketPosition) is { } position)
                        PositionReceived?.Invoke(position);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
            {
                LogFailed(logger, exception, TelemetryTransport.ServerSentEvents);
                StateChanged?.Invoke("Reconnecting");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    // SignalR connects by itself and not through IHttpClientFactory, so service discovery doesn't name the control room for it: the
    // address is read from where the AppHost put it (services:control-room:https:0).
    private Uri ControlRoomAddress() =>
        new(
            configuration["services:control-room:https:0"]
         ?? configuration["services:control-room:http:0"]
         ?? throw new InvalidOperationException("The control room has no address. The AppHost gives it one (services:control-room:https:0).")
        );

    [LoggerMessage(Level = LogLevel.Warning, Message = "Listening to the control room over {Transport} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, TelemetryTransport transport);
}
