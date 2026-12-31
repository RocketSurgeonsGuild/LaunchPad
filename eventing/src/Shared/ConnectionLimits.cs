using System.Security.Claims;

namespace Rocket.Surgery.LaunchPad.Events.Producers;

/// <summary>
///     Counts the clients connected to the event hosts of one transport: all of them, and those of each user. A client that isn't signed in, or
///     whose sign-in has no user ID, counts only as one of all.
/// </summary>
/// <param name="perUser">How many connections one user can have, or null for any number.</param>
/// <param name="total">How many connections there can be, or null for any number.</param>
internal sealed class ConnectionLimits(int? perUser, int? total)
{
    private readonly Lock _lock = new();
    private readonly Dictionary<(string Issuer, string Id), int> _users = [];
    private int _count;

    /// <summary>What a client is refused for now, or null when it can connect.</summary>
    public ConnectionRefusal? Check(ClaimsPrincipal user)
    {
        var key = KeyOf(user);
        lock (_lock) return Refusal(key);
    }

    /// <summary>Counts a client until the slot is disposed.</summary>
    /// <param name="user">The client's user.</param>
    /// <param name="refusal">What it is refused for, when there is no slot.</param>
    public Slot? Take(ClaimsPrincipal user, out ConnectionRefusal? refusal)
    {
        var key = KeyOf(user);
        lock (_lock)
        {
            refusal = Refusal(key);
            if (refusal is { }) return null;
            _count++;
            if (key is { } own) _users[own] = _users.GetValueOrDefault(own) + 1;
            return new(this, key);
        }
    }

    private ConnectionRefusal? Refusal((string Issuer, string Id)? key) =>
        perUser is { } most && key is { } own && _users.GetValueOrDefault(own) >= most ? ConnectionRefusal.User
        : _count >= total ? ConnectionRefusal.Instance
        : null;

    private void Release((string Issuer, string Id)? key)
    {
        lock (_lock)
        {
            _count--;
            if (key is not { } own) return;
            if (_users[own] == 1) _users.Remove(own);
            else _users[own]--;
        }
    }

    // Two authorities can each have a user with the same ID.
    private static (string Issuer, string Id)? KeyOf(ClaimsPrincipal user) =>
        user.Identity is { IsAuthenticated: true } && ( user.FindFirst(ClaimTypes.NameIdentifier) ?? user.FindFirst("sub") ) is { Value: not "" } claim ? (claim.Issuer, claim.Value) : null;

    /// <summary>One connection that is counted.</summary>
    internal sealed class Slot(ConnectionLimits limits, (string Issuer, string Id)? key) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0) limits.Release(key);
        }
    }
}

/// <summary>Which limit a client is over.</summary>
internal enum ConnectionRefusal
{
    User,
    Instance,
}
