using Microsoft.Azure.Functions.Worker;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     What a run of a timer says about its schedule.
/// </summary>
internal static class TimerSchedule
{
    /// <summary>
    ///     How long until the next run, going by the last one. The first run doesn't know it, and neither does a timer that runs more than once in
    ///     a minute: an hour is long enough for most, and the next run replaces what was counted now.
    /// </summary>
    public static TimeSpan Interval(TimerInfo timer) =>
        timer.ScheduleStatus is { Last.Year: > 1 } status && status.Next > status.Last ? status.Next - status.Last : TimeSpan.FromHours(1);
}
