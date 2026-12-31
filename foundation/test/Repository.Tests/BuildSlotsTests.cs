using Builds.TestSupport;

namespace Repository.Tests;

/// <summary>
///     The slots the suites that start builds share. Each suite is a process of its own, which here is a <see cref="BuildSlots" /> of its own: both
///     know nothing of each other but the files.
/// </summary>
public class BuildSlotsTests
{
    [Test]
    [Category("RealTime")]
    public async Task Should_Share_The_Slots(CancellationToken cancellationToken)
    {
        var folder = ThrowawayFolder.CreateTemporary("slots");
        try
        {
            var one = new BuildSlots(folder, 2);
            var other = new BuildSlots(folder, 2);
            using var first = await one.Take(cancellationToken);
            var second = await other.Take(cancellationToken);

            var third = one.Take(cancellationToken);
            await Task.WhenAny(third, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));
            await Assert.That(third.IsCompleted).IsFalse();

            second.Dispose();
            using var taken = await third.WaitAsync(TimeSpan.FromMinutes(1), cancellationToken);
        }
        finally
        {
            ThrowawayFolder.Delete(folder);
        }
    }

    [Test]
    public async Task Should_Stop_Waiting_When_It_Is_Cancelled(CancellationToken cancellationToken)
    {
        var folder = ThrowawayFolder.CreateTemporary("slots");
        try
        {
            var slots = new BuildSlots(folder, 1);
            using var taken = await slots.Take(cancellationToken);
            using var cancelled = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

            await Assert.That(() => slots.Take(cancelled.Token)).Throws<OperationCanceledException>();
        }
        finally
        {
            ThrowawayFolder.Delete(folder);
        }
    }
}
