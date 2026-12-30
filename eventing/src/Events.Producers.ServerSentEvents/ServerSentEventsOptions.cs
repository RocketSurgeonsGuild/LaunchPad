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

    // The longest period a PeriodicTimer takes.
    private static readonly TimeSpan _maximumInterval = TimeSpan.FromMilliseconds(uint.MaxValue - 1);
}
