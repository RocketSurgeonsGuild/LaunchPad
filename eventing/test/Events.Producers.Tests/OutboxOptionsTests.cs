using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>A duration no outbox can work with fails where it is set, and says what it may be.</summary>
public class OutboxOptionsTests
{
    [Test]
    public async Task Should_Take_A_Duration_In_Its_Range_Only()
    {
        var outbox = new OutboxOptions();
        await Range(value => outbox.LeaseDuration = value, "LeaseDuration", TimeSpan.FromSeconds(1), TimeSpan.FromHours(1));
        await Range(value => outbox.PollingInterval = value, "PollingInterval", TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1));
        await Range(value => outbox.MaxRetryDelay = value, "MaxRetryDelay", TimeSpan.FromMilliseconds(1), TimeSpan.FromHours(1));
    }

    private static async Task Range(Action<TimeSpan> set, string name, TimeSpan minimum, TimeSpan maximum)
    {
        set(minimum);
        set(maximum);
        foreach (var value in new[] { minimum - TimeSpan.FromTicks(1), maximum + TimeSpan.FromTicks(1) })
        {
            var thrown = await Assert.That(() => set(value)).Throws<ArgumentOutOfRangeException>();
            await thrown!.ParamName.Should().BeEqualTo(name);
            await thrown.Message.Should().Contain($"{minimum}").And.Contain($"{maximum}");
        }
    }
}
