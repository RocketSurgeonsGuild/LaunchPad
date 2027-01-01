using System.Data;

using Rocket.Surgery.LaunchPad.Durations;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     How the inboxes of an application record the events they handle, and for how long.
/// </summary>
[PublicAPI]
public sealed class InboxOptions
{
    /// <summary>
    ///     How long an event is remembered, 7 days by default. One that is delivered again later than that is handled again, so it has to be
    ///     longer than an event can stay with the broker after it was handled.
    /// </summary>
    public TimeSpan Retention { get; set => field = DurationRange.Check(value, TimeSpan.FromMinutes(1), TimeSpan.FromDays(3650), nameof(Retention)); } = TimeSpan.FromDays(7);

    /// <summary>
    ///     How isolated the transaction is that every handler of a received event runs in, as it can't begin one of its own. The default is
    ///     <see cref="IsolationLevel.ReadCommitted" />. In a stricter one the database can refuse a statement or the commit because of another
    ///     transaction, and the event is delivered again. A database can have to allow <see cref="IsolationLevel.Snapshot" /> first, as SQL
    ///     Server's does, or not have it, as SQLite.
    /// </summary>
    public IsolationLevel IsolationLevel { get; set; } = IsolationLevel.Unspecified;

    /// <summary>
    ///     Whether a background service of this application deletes older events from the inboxes, as it does by default. Without it something
    ///     else has to call <see cref="IInboxCleaner.CleanAsync" />, such as another application with the same database, or the inboxes grow. An Azure
    ///     Functions application with LaunchPad's timer for the inbox has no such service, whatever this says.
    /// </summary>
    public bool CleanInBackground { get; set; } = true;

    /// <summary>
    ///     How often the background service does that, an hour by default. Every instance does it, which costs the database next to nothing
    ///     when another has just done it.
    /// </summary>
    public TimeSpan CleaningInterval { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromDays(1), nameof(CleaningInterval)); } = TimeSpan.FromHours(1);

    /// <summary>
    ///     How often an instance counts what is in the inbox while something listens to its metrics, a minute by default. Without a listener nothing
    ///     is counted.
    /// </summary>
    public TimeSpan MeasuringInterval { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1), nameof(MeasuringInterval)); } = TimeSpan.FromMinutes(1);

    /// <summary>
    ///     How far the events in the inbox are counted, 100,000 by default: an inbox with more says this many. It keeps a long inbox from being read
    ///     as a whole each time.
    /// </summary>
    public int MaxMeasured
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 100_000;
}
