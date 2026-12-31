using System.Diagnostics.Metrics;
using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Events.Producers;

/// <summary>
///     Counts the clients connected to the event hosts of one transport: all of them, and those of each user. A client that isn't signed in, or
///     whose sign-in has no user ID, counts only as one of all. The metric <c>launchpad.events.clients</c> has those of each event host.
/// </summary>
internal sealed class ConnectionLimits : IDisposable
{
    private readonly int? _perUser;
    private readonly int? _total;
    private readonly Meter _meter = EventsInstrumentation.CreateMeter();
    private readonly Dictionary<string, int> _hosts = [with(StringComparer.Ordinal)];
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Issuer, string Id), int> _users = [];
    private int _count;

    /// <summary>Starts with no client.</summary>
    /// <param name="perUser">How many connections one user can have, or null for any number.</param>
    /// <param name="total">How many connections there can be, or null for any number.</param>
    /// <param name="transport">The transport, for the metric.</param>
    /// <param name="clean">Releases the clients that are gone without anybody having noticed, before they are counted for the metric.</param>
    public ConnectionLimits(int? perUser, int? total, string transport, Action? clean = null)
    {
        (_perUser, _total) = (perUser, total);
        // Asked for and not counted up and down, so whoever begins to listen later gets the right number as well.
        _meter.CreateObservableUpDownCounter(
            "launchpad.events.clients",
            () =>
            {
                clean?.Invoke();
                lock (_lock)
                {
                    return _hosts.Select(host => new Measurement<int>(host.Value, new(EventsInstrumentation.EventHostTag, host.Key), new("messaging.system", transport))).ToArray();
                }
            },
            "{client}",
            "Clients that are connected to the event host."
        );
    }

    public void Dispose() => _meter.Dispose();

    /// <summary>What a client is refused for now, or null when it can connect.</summary>
    public ConnectionRefusal? Check(ClaimsPrincipal user)
    {
        var key = KeyOf(user);
        lock (_lock) return Refusal(key);
    }

    /// <summary>Counts a client until the slot is disposed.</summary>
    /// <param name="user">The client's user.</param>
    /// <param name="eventHost">The full name of the event host it connects to.</param>
    /// <param name="refusal">What it is refused for, when there is no slot.</param>
    public Slot? Take(ClaimsPrincipal user, string eventHost, out ConnectionRefusal? refusal)
    {
        var key = KeyOf(user);
        lock (_lock)
        {
            refusal = Refusal(key);
            if (refusal is { }) return null;
            _count++;
            if (key is { } own) _users[own] = _users.GetValueOrDefault(own) + 1;
            _hosts[eventHost] = _hosts.GetValueOrDefault(eventHost) + 1;
            return new(this, key, eventHost);
        }
    }

    private ConnectionRefusal? Refusal((string Issuer, string Id)? key) =>
        _perUser is { } most && key is { } own && _users.GetValueOrDefault(own) >= most ? ConnectionRefusal.User
        : _count >= _total ? ConnectionRefusal.Instance
        : null;

    private void Release((string Issuer, string Id)? key, string eventHost)
    {
        lock (_lock)
        {
            _count--;
            // Not removed: a metric that is gone isn't one that is zero.
            _hosts[eventHost]--;
            if (key is not { } own) return;
            if (_users[own] == 1) _users.Remove(own);
            else _users[own]--;
        }
    }

    // Two authorities can each have a user with the same ID.
    private static (string Issuer, string Id)? KeyOf(ClaimsPrincipal user) =>
        user.Identity is { IsAuthenticated: true } && ( user.FindFirst(ClaimTypes.NameIdentifier) ?? user.FindFirst("sub") ) is { Value: not "" } claim ? (claim.Issuer, claim.Value) : null;

    /// <summary>One connection that is counted.</summary>
    internal sealed class Slot(ConnectionLimits limits, (string Issuer, string Id)? key, string eventHost) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) limits.Release(key, eventHost);
        }
    }
}

/// <summary>Which limit a client is over.</summary>
internal enum ConnectionRefusal
{
    User,
    Instance,
}
