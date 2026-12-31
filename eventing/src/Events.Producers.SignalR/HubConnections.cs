using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Lets clients connect to the hubs of the event hosts, or refuses them before SignalR gets the request: the hub hears of a client only when
///     it can't be answered with a status any more.
/// </summary>
/// <remarks>
///     A connection over a WebSocket or server-sent events is one request, which lasts as long as the connection does. One over long polling is
///     many, and between two of them nothing says that it is still there, so it counts until SignalR would give it up as well. With SignalR's
///     stateful reconnect, which an application can turn on, a client whose WebSocket was lost needs a place again when it comes back.
/// </remarks>
internal sealed class HubConnections : IDisposable
{
    // What SignalR uses when the application sets nothing.
    private static readonly TimeSpan _defaultDisconnectTimeout = TimeSpan.FromSeconds(15);

    private readonly ConnectionLimits _limits;
    private readonly TimeSpan _disconnectTimeout;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _lock = new();
    // By the hub's options too, as another hub doesn't know the ID.
    private readonly Dictionary<(HttpConnectionDispatcherOptions Hub, string Id), Connection> _connections = [];
    private long _lastCleaned;

    public HubConnections(IOptions<SignalREventsOptions> options, IOptions<ConnectionOptions> connectionOptions, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _lastCleaned = timeProvider.GetTimestamp();
        _disconnectTimeout = connectionOptions.Value.DisconnectTimeout ?? _defaultDisconnectTimeout;
        CloseOnAuthenticationExpiration = options.Value.CloseOnAuthenticationExpiration;
        _limits = new(options.Value.MaxConnectionsPerUser, options.Value.MaxConnections, "signalr", Clean);
    }

    /// <summary>Whether event hosts disconnect a client whose token expires, unless one decides for itself.</summary>
    public bool CloseOnAuthenticationExpiration { get; }

    public void Dispose() => _limits.Dispose();

    /// <summary>A client asks how it can connect. It is told here that it can't, as its client would try one transport after the other.</summary>
    public async Task NegotiateAsync(HttpContext context, RequestDelegate next, HttpConnectionDispatcherOptions dispatcher)
    {
        if (await HasExpiredAsync(context, dispatcher).ConfigureAwait(false))
        {
            await EventConnection.ChallengeAsync(context).ConfigureAwait(false);
            return;
        }

        Clean();
        if (_limits.Check(context.User) is { } refusal)
        {
            await EventConnection.RefuseAsync(context, refusal).ConfigureAwait(false);
            return;
        }

        await next(context).ConfigureAwait(false);
    }

    /// <summary>Every other request of a connection.</summary>
    public async Task ConnectAsync(HttpContext context, RequestDelegate next, HttpConnectionDispatcherOptions dispatcher, string eventHost)
    {
        // Nobody else knows the ID of a connection. A WebSocket whose client didn't negotiate has none.
        var id = context.Request.Query["id"] is [{ Length: > 0 } token] ? token : null;
        var key = (dispatcher, id!);
        // CONNECT is how a WebSocket begins over HTTP/2.
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsConnect(context.Request.Method))
        {
            await next(context).ConfigureAwait(false);
            // How a client that polls leaves. SignalR refuses it for the other transports, whose connection goes on.
            if (id is { } && HttpMethods.IsDelete(context.Request.Method) && context.Response.StatusCode == StatusCodes.Status202Accepted) Remove(key);
            return;
        }

        // For each poll, as SignalR reads the expiry of each.
        var isExpired = await HasExpiredAsync(context, dispatcher).ConfigureAwait(false);
        if (id is null || !TryBegin(key))
        {
            if (isExpired)
            {
                await EventConnection.ChallengeAsync(context).ConfigureAwait(false);
                return;
            }

            Clean();
            if (_limits.Take(context.User, eventHost, out var refusal) is not { } slot)
            {
                await EventConnection.RefuseAsync(context, refusal!.Value).ConfigureAwait(false);
                return;
            }

            if (id is null)
            {
                using (slot) await next(context).ConfigureAwait(false);
                return;
            }

            Begin(key, slot);
        }

        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            End(key, context.WebSockets.IsWebSocketRequest || IsServerSentEvents(context.Request), context.Response.StatusCode);
        }
    }

    // As SignalR tells the two transports apart that begin with a GET.
    private static bool IsServerSentEvents(HttpRequest request) =>
        request.GetTypedHeaders().Accept is { } accept && accept.Any(static type => type.MediaType.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase));

    private async ValueTask<bool> HasExpiredAsync(HttpContext context, HttpConnectionDispatcherOptions dispatcher) =>
        dispatcher.CloseOnAuthenticationExpiration && await EventConnection.ExpiresAtAsync(context).ConfigureAwait(false) <= _timeProvider.GetUtcNow();

    // The next poll, or a client whose WebSocket was lost and that goes on with a new one.
    private bool TryBegin((HttpConnectionDispatcherOptions, string) key)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(key, out var connection)) return false;
            connection.Requests++;
            return true;
        }
    }

    private void Begin((HttpConnectionDispatcherOptions, string) key, ConnectionLimits.Slot slot)
    {
        lock (_lock)
        {
            // Two first requests at once: SignalR refuses one of them.
            if (_connections.TryGetValue(key, out var connection)) slot.Dispose();
            else _connections.Add(key, connection = new(slot));
            connection.Requests++;
        }
    }

    // SignalR refuses a request that doesn't fit the connection, such as one for another transport, and keeps the connection. So the place is given
    // back only for an answer that says the connection has ended, or where none has said yet that there is one.
    private void End((HttpConnectionDispatcherOptions, string) key, bool isStream, int status)
    {
        lock (_lock)
        {
            if (!_connections.TryGetValue(key, out var connection)) return;
            var hasEnded = isStream ? status is StatusCodes.Status101SwitchingProtocols or StatusCodes.Status200OK : status is StatusCodes.Status204NoContent or StatusCodes.Status404NotFound;
            connection.IsPolled |= !isStream && status == StatusCodes.Status200OK;
            connection.Requests--;
            connection.LastSeen = _timeProvider.GetTimestamp();
            if (connection.Requests == 0 && ( hasEnded || !connection.IsPolled )) Remove(key);
        }
    }

    private void Remove((HttpConnectionDispatcherOptions, string) key)
    {
        lock (_lock)
        {
            if (_connections.Remove(key, out var connection)) connection.Slot.Dispose();
        }
    }

    // Clients that stopped polling without a word.
    private void Clean()
    {
        lock (_lock)
        {
            if (_timeProvider.GetElapsedTime(_lastCleaned) < TimeSpan.FromSeconds(1)) return;
            _lastCleaned = _timeProvider.GetTimestamp();
            foreach (var (key, connection) in _connections)
            {
                if (connection.Requests == 0 && _timeProvider.GetElapsedTime(connection.LastSeen) >= _disconnectTimeout) Remove(key);
            }
        }
    }

    private sealed class Connection(ConnectionLimits.Slot slot)
    {
        public ConnectionLimits.Slot Slot => slot;

        public int Requests { get; set; }

        public bool IsPolled { get; set; }

        public long LastSeen { get; set; }
    }
}
