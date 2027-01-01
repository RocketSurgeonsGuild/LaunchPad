namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What is in an inbox at one moment.
/// </summary>
/// <param name="Remembered">How many events are remembered as handled.</param>
/// <param name="Oldest">When the one was handled that is remembered the longest, in UTC, or null when there is none.</param>
[PublicAPI]
public sealed record InboxContents(int Remembered, DateTimeOffset? Oldest)
{
    /// <summary>
    ///     How long ago the event was handled that is remembered the longest, or null when there is none.
    /// </summary>
    /// <param name="now">The time now.</param>
    /// <returns>The time since it was handled. It is never negative, although the clocks of two instances can disagree.</returns>
    public TimeSpan? OldestAge(DateTimeOffset now) =>
        Oldest is not { } oldest ? null
        : now - oldest is { Ticks: > 0 } age ? age
        : TimeSpan.Zero;
}
