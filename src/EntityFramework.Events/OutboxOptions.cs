namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     How the outbox is sent.
/// </summary>
[PublicAPI]
public sealed class OutboxOptions
{
    /// <summary>
    ///     How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it
    ///     up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for
    ///     that. It has to be longer than a transport may take for one send (<see cref="LaunchPad.Events.IEventSender.MaxSendDuration" />).
    /// </summary>
    public TimeSpan LeaseDuration { get; set => field = Between(value, TimeSpan.FromSeconds(1), TimeSpan.FromHours(1), nameof(LeaseDuration)); } = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     How often the sending instance looks for new events when it has sent them all, a second by default.
    /// </summary>
    public TimeSpan PollingInterval { get; set => field = Between(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(PollingInterval)); } = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     How many events are read from the outbox at a time, 100 by default.
    /// </summary>
    public int BatchSize
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 100;

    /// <summary>
    ///     The longest the sender waits before it tries again when the broker or the database can't be reached, 30 seconds by default. It starts
    ///     with a second and doubles the wait each time. Nothing is ever given up because of it.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set => field = Between(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(MaxRetryDelay)); } = TimeSpan.FromSeconds(30);

    private static TimeSpan Between(TimeSpan value, TimeSpan minimum, TimeSpan maximum, string name) =>
        value >= minimum && value <= maximum ? value : throw new ArgumentOutOfRangeException(name, value, $"It has to be between {minimum} and {maximum}.");
}
