using System.Collections.Concurrent;

using Microsoft.Extensions.Time.Testing;

namespace Rocket.Surgery.LaunchPad.Tests;

/// <summary>
///     A clock that says when something waits for it, so a test can move it once, by just the time that is waited for. That is needed where what
///     comes after depends on how much time has passed.
/// </summary>
internal sealed class WaitedClock(DateTimeOffset start) : FakeTimeProvider(start)
{
    private readonly ConcurrentQueue<TimeSpan> _waits = [];

    /// <summary>How often something began to wait for so long, a wait that is over included.</summary>
    public int Waits(TimeSpan time) => _waits.Count(wait => wait == time);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        // Only now, as moving the clock has an effect on it from here on.
        _waits.Enqueue(dueTime);
        return timer;
    }
}
