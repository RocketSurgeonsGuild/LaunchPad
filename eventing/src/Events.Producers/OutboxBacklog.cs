namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What is in an outbox at one moment.
/// </summary>
/// <param name="Waiting">How many messages wait to be sent.</param>
/// <param name="Oldest">When the event was published that is first in line, in UTC, or null when none waits.</param>
/// <param name="Refused">How many messages the broker refused. They are not among those that wait.</param>
[PublicAPI]
public sealed record OutboxBacklog(int Waiting, DateTime? Oldest, int Refused)
{
    /// <summary>
    ///     How long the event that is first in line has waited, or null when none waits.
    /// </summary>
    /// <param name="now">The time now.</param>
    /// <returns>The time since it was published. It is never negative, although the clocks of two instances can disagree.</returns>
    public TimeSpan? OldestAge(DateTimeOffset now) =>
        // A store can leave out that it is UTC, and then it would be taken for local time.
        Oldest is not { } oldest ? null
        : now.UtcDateTime - DateTime.SpecifyKind(oldest, DateTimeKind.Utc) is { Ticks: > 0 } age ? age
        : TimeSpan.Zero;
}
