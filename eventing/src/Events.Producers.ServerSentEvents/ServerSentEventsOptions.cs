namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

/// <summary>
///     How the event hosts over server-sent events treat the clients connected to them.
/// </summary>
[PublicAPI]
public sealed class ServerSentEventsOptions
{
    /// <summary>
    ///     How many events can wait for one client, 256 by default. A client that falls further behind is disconnected, as it would miss events
    ///     without knowing it; it can connect again. It has to be at least 1.
    /// </summary>
    public int ClientBufferCapacity
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 256;

    /// <summary>
    ///     How often a comment is sent to a client, so that no proxy closes a connection it takes for idle. 15 seconds by default;
    ///     <see cref="Timeout.InfiniteTimeSpan" /> sends none.
    /// </summary>
    public TimeSpan KeepAliveInterval
    {
        get;
        set
        {
            if (value != Timeout.InfiniteTimeSpan && ( value < TimeSpan.FromMilliseconds(1) || value > _maximumInterval ))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, $"The interval has to be between a millisecond and {_maximumInterval}, or infinite.");
            }

            field = value;
        }
    } = TimeSpan.FromSeconds(15);

    /// <summary>
    ///     Whether a client's stream ends when its token or sign-in expires, as it does by default. It can connect again with a new one. A host
    ///     that allows anonymous clients ends none.
    /// </summary>
    public bool CloseOnAuthenticationExpiration { get; set; } = true;

    /// <summary>
    ///     How many streams one user can have from the event hosts of this instance over server-sent events, 100 by default, or null for any number.
    ///     One more is answered with 429. Streams without a user ID count only for <see cref="MaxConnections" />. It has to be at least 1.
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
    ///     How many streams all clients together can have from the event hosts of this instance over server-sent events, 10,000 by default, or null
    ///     for any number. One more is answered with 503. It has to be at least 1.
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

    // The longest period a PeriodicTimer takes.
    private static readonly TimeSpan _maximumInterval = TimeSpan.FromMilliseconds(uint.MaxValue - 1);
}
