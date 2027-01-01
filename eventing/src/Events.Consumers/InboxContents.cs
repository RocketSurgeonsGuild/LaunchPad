namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What is in an inbox at one moment.
/// </summary>
/// <param name="Remembered">How many events are remembered as handled.</param>
/// <param name="Oldest">When the one was handled that is remembered the longest, in UTC, or null when there is none.</param>
[PublicAPI]
public sealed record InboxContents(int Remembered, DateTime? Oldest)
{
    /// <summary>
    ///     How long ago the event was handled that is remembered the longest, or null when there is none.
    /// </summary>
    /// <param name="now">The time now.</param>
    /// <returns>The time since it was handled. It is never negative, although the clocks of two instances can disagree.</returns>
    public TimeSpan? OldestAge(DateTimeOffset now) =>
        // A store can leave out that it is UTC, and then it would be taken for local time.
        Oldest is not { } oldest ? null
        : now.UtcDateTime - DateTime.SpecifyKind(oldest, DateTimeKind.Utc) is { Ticks: > 0 } age ? age
        : TimeSpan.Zero;
}
