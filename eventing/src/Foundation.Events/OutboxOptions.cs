namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     How the outboxes of an application are sent.
/// </summary>
[PublicAPI]
public sealed class OutboxOptions
{
    /// <summary>
    ///     Whether a background service of this application sends the outboxes, as it does by default. Without it they are only sent when
    ///     something else calls <see cref="IOutboxSender.SendAllAsync" />, such as the timer of an Azure Functions application, or by another
    ///     application on the same database.
    /// </summary>
    public bool SendInBackground { get; set; } = true;

    /// <summary>
    ///     How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it
    ///     up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for
    ///     that. It has to be longer than a transport may take for one send (<see cref="IEventSender.MaxSendDuration" />).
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

    /// <summary>How long to wait after this many failures in a row.</summary>
    internal TimeSpan RetryDelay(int failures)
    {
        // Thirty doublings are far past the longest delay there can be.
        var delay = TimeSpan.FromSeconds(1) * Math.Pow(2, Math.Min(failures - 1, 30));
        return delay < MaxRetryDelay ? delay : MaxRetryDelay;
    }

    internal static TimeSpan Between(TimeSpan value, TimeSpan minimum, TimeSpan maximum, string name) =>
        value >= minimum && value <= maximum ? value : throw new ArgumentOutOfRangeException(name, value, $"It has to be between {minimum} and {maximum}.");
}
