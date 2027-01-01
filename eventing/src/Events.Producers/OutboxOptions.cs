using Rocket.Surgery.LaunchPad.Durations;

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
    ///     application on the same database. An Azure Functions application with LaunchPad's timer for the outbox has no such service, whatever
    ///     this says.
    /// </summary>
    public bool SendInBackground { get; set; } = true;

    /// <summary>
    ///     How long an instance is the one that sends after it last said so, a minute by default. It renews the lease while it runs, and gives it
    ///     up when it stops. When it is killed, another instance takes over once the lease has ended, so this is the longest an event waits for
    ///     that. It has to be longer than a transport may take for one send (<see cref="IEventSender.MaxSendDuration" />).
    /// </summary>
    public TimeSpan LeaseDuration { get; set => field = DurationRange.Check(value, TimeSpan.FromSeconds(1), TimeSpan.FromHours(1), nameof(LeaseDuration)); } = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     How often the sending instance looks for new events when it has sent them all, a second by default.
    /// </summary>
    public TimeSpan PollingInterval { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(PollingInterval)); } = TimeSpan.FromSeconds(1);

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
    public TimeSpan MaxRetryDelay { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(MaxRetryDelay)); } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     After how many failed attempts to send it an event is logged as an error, 20 by default, which takes about eight minutes when the broker
    ///     can't be reached. It is logged once and stays in the outbox, and is tried again as before.
    /// </summary>
    public int ReportAttempts
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 20;

    /// <summary>
    ///     How long after its publish an event that can't be sent is logged as an error, even before it has failed
    ///     <see cref="ReportAttempts" /> times. An hour by default. It counts from the publish for a refused event that is sent again too.
    /// </summary>
    public TimeSpan ReportAge { get; set => field = DurationRange.Check(value, TimeSpan.FromSeconds(1), TimeSpan.FromDays(3650), nameof(ReportAge)); } = TimeSpan.FromHours(1);

    /// <summary>
    ///     How long an event that the broker refused stays in the outbox, 30 days by default. Until then <see cref="IRefusedEvents" /> can send it
    ///     again. Null keeps refused events until the application deletes them.
    /// </summary>
    public TimeSpan? RefusedRetention
    {
        get;
        set => field = value is { } retention ? DurationRange.Check(retention, TimeSpan.FromMinutes(1), TimeSpan.FromDays(3650), nameof(RefusedRetention)) : null;
    } = TimeSpan.FromDays(30);

    /// <summary>
    ///     How often an instance counts what is in the outbox while something listens to its metrics, 15 seconds by default. A health check that
    ///     is asked more often gets the same answer again. Without a listener or a health check nothing is counted.
    /// </summary>
    public TimeSpan MeasuringInterval { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(MeasuringInterval)); } = TimeSpan.FromSeconds(15);

    /// <summary>
    ///     How far the events in the outbox are counted, 10,000 by default: an outbox with more says this many. It keeps a long outbox from being
    ///     read as a whole each time.
    /// </summary>
    public int MaxMeasured
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 10_000;

    /// <summary>How long to wait after this many failures in a row.</summary>
    internal TimeSpan RetryDelay(int failures)
    {
        // Thirty doublings are far past the longest delay there can be.
        var delay = TimeSpan.FromSeconds(1) * Math.Pow(2, Math.Min(failures - 1, 30));
        return delay < MaxRetryDelay ? delay : MaxRetryDelay;
    }
}
