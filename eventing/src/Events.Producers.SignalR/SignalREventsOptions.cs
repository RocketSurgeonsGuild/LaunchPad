using Microsoft.AspNetCore.Http.Connections;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     How the event hosts over SignalR treat the clients connected to them. An application's own hubs are left alone.
/// </summary>
[PublicAPI]
public sealed class SignalREventsOptions
{
    /// <summary>
    ///     Whether a client is disconnected when its token or sign-in expires, as it is by default. It can connect again with a new one. This is
    ///     <see cref="HttpConnectionDispatcherOptions.CloseOnAuthenticationExpiration" /> of every event host, and one that sets that in its
    ///     <c>ConfigureConnections</c> decides for itself. A host that allows anonymous clients doesn't disconnect any unless it says so there.
    /// </summary>
    public bool CloseOnAuthenticationExpiration { get; set; } = true;

    /// <summary>
    ///     How many connections one user can have to the event hosts of this instance over SignalR, 100 by default, or null for any number. One more
    ///     is answered with 429. Connections without a user ID count only for <see cref="MaxConnections" />. It has to be at least 1.
    /// </summary>
    public int? MaxConnectionsPerUser
    {
        get;
        set
        {
            if (value is { } most) ArgumentOutOfRangeException.ThrowIfLessThan(most, 1, nameof(value));
            field = value;
        }
    } = 100;

    /// <summary>
    ///     How many connections all clients together can have to the event hosts of this instance over SignalR, 10,000 by default, or null for any
    ///     number. One more is answered with 503. It has to be at least 1.
    /// </summary>
    public int? MaxConnections
    {
        get;
        set
        {
            if (value is { } most) ArgumentOutOfRangeException.ThrowIfLessThan(most, 1, nameof(value));
            field = value;
        }
    } = 10_000;
}
