using Rocket.Surgery.LaunchPad.Events;

namespace Events.Consumers.Tests;

/// <summary>A duration no inbox can work with fails where it is set, and says what it may be.</summary>
public class InboxOptionsTests
{
    [Test]
    public async Task Should_Take_A_Duration_In_Its_Range_Only()
    {
        var inbox = new InboxOptions();
        await Range(value => inbox.Retention = value, "Retention", TimeSpan.FromMinutes(1), TimeSpan.FromDays(3650));
        await Range(value => inbox.CleaningInterval = value, "CleaningInterval", TimeSpan.FromMilliseconds(1), TimeSpan.FromDays(1));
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
