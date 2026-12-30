using Rocket.Surgery.LaunchPad.Durations;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     How the events of committed changes are pushed to connected clients, which happens in the background.
/// </summary>
[PublicAPI]
public sealed class EventPushOptions
{
    /// <summary>
    ///     How many events can wait to be pushed by one event host, 1000 by default. An event that finds the queue full is not pushed, and
    ///     logged as a warning. A commit hands over all of its events at once, so make this larger than the most events one commit has.
    /// </summary>
    public int QueueSize
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 1000;

    /// <summary>
    ///     How long an application that stops waits for the events that are still to be pushed, five seconds by default. It is part of the host's
    ///     own <c>ShutdownTimeout</c>.
    /// </summary>
    public TimeSpan StopTimeout { get; set => field = DurationRange.Check(value, TimeSpan.Zero, TimeSpan.FromHours(1), nameof(StopTimeout)); } = TimeSpan.FromSeconds(5);
}
