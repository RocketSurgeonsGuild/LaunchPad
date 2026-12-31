using Joinery.Dovetail;

using Microsoft.Extensions.DependencyInjection;

using NodaTime.Testing.TimeZones;

using Rocket.Surgery.LaunchPad.NodaTime;
using Rocket.Surgery.LaunchPad.NodaTime.Joints;

namespace NodaTime.Tests;

public class TimeJointTests() : LoggerTest<TestRecord>(TestRecord.Create())
{
    [Test]
    public async Task Should_Register_The_System_Clock()
    {
        var provider = await CreateProvider(builder => builder);

        await provider.GetRequiredService<TimeProvider>().Should().BeEqualTo(TimeProvider.System);
        await provider.GetRequiredService<IClock>().Should().BeEqualTo(SystemClock.Instance);
        await provider.GetRequiredService<IDateTimeZoneProvider>().VersionId.Should().BeEqualTo(DateTimeZoneProviders.Tzdb.VersionId);
    }

    [Test]
    public async Task Should_Read_The_NodaTime_Options_From_The_Context()
    {
        var source = new FakeDateTimeZoneSource.Builder { VersionId = "launchpad-test", }.Build();

        var provider = await CreateProvider(builder => builder.Set(new NodaTimeOptions { DateTimeZoneSource = source, }));

        await provider.GetRequiredService<IDateTimeZoneProvider>().VersionId.Should().BeEqualTo("launchpad-test");
    }

    private static async Task<IServiceProvider> CreateProvider(Func<DovetailContextBuilder, DovetailContextBuilder> configure)
    {
        var builder = DovetailContextBuilder.Create([], new Dictionary<object, object>(), DovetailHostType.UnitTest, []);
        builder.AppendJoint<TimeJoint>();

        var services = await TestJoints.ApplyServicesAsync(await DovetailContext.FromAsync(configure(builder)));
        return services.BuildServiceProvider();
    }
}
