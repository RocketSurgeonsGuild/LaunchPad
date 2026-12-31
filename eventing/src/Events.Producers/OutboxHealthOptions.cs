using Microsoft.Extensions.Diagnostics.HealthChecks;

using Rocket.Surgery.LaunchPad.Durations;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     When the health check of an outbox reports that it falls behind.
/// </summary>
[PublicAPI]
public sealed class OutboxHealthOptions
{
    /// <summary>
    ///     How long the event that is first in line may wait, five minutes by default. An application whose outbox is sent on a timer needs more
    ///     than the time between two runs.
    /// </summary>
    public TimeSpan MaxAge { get; set => field = DurationRange.Check(value, TimeSpan.FromSeconds(1), TimeSpan.FromDays(3650), nameof(MaxAge)); } = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     How many events may wait, or null, the default, for any number. The outbox is counted that far then, even where that is further than
    ///     <see cref="OutboxOptions.MaxMeasured" />.
    /// </summary>
    public int? MaxWaiting
    {
        get;
        set
        {
            if (value is { } most) ArgumentOutOfRangeException.ThrowIfLessThan(most, 0);
            field = value;
        }
    }

    /// <summary>
    ///     What the check answers for an outbox that falls behind or can't be read, <see cref="HealthStatus.Degraded" /> by default: it doesn't
    ///     help an outbox that waits for its broker to take the application out of rotation.
    /// </summary>
    public HealthStatus FailureStatus { get; set; } = HealthStatus.Degraded;
}
