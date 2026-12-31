using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Events.AzureServiceBus.Tests;

/// <summary>A duration the receiver can't work with fails where it is set.</summary>
public class AzureServiceBusOptionsTests
{
    [Test]
    public async Task Should_Take_A_Duration_In_Its_Range_Only()
    {
        var options = new AzureServiceBusOptions();
        await Range(value => options.MaxHandlingTime = value, "MaxHandlingTime", TimeSpan.FromMilliseconds(1));
        await Range(value => options.RetryDelay = value, "RetryDelay", TimeSpan.Zero);
        await Range(value => options.MaxRetryDelay = value, "MaxRetryDelay", TimeSpan.Zero);
    }

    private static async Task Range(Action<TimeSpan> set, string name, TimeSpan minimum)
    {
        var maximum = TimeSpan.FromDays(1);
        set(minimum);
        set(maximum);
        foreach (var value in new[] { minimum - TimeSpan.FromTicks(1), maximum + TimeSpan.FromTicks(1) })
        {
            var thrown = await Assert.That(() => set(value)).Throws<ArgumentOutOfRangeException>();
            await thrown!.ParamName.Should().BeEqualTo(name);
        }
    }
}
