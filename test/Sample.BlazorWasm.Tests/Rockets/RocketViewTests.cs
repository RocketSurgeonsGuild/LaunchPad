using Bunit;
using Sample.BlazorWasm.Tests.Helpers;

using ViewPage = Sample.BlazorWasm.Pages.Rockets.View;

namespace Sample.BlazorWasm.Tests.Rockets;

/// <summary>The rocket page shows the rocket and its launches, and links them to the launch record forms.</summary>
public class RocketViewTests
{
    [Test]
    public async Task Should_Show_A_Rocket_And_Link_Its_Launches_To_Their_Forms()
    {
        var rocketId = Guid.Parse("0058f30b-982a-9428-aa4e-aa704a6eb989");
        var launchRecordId = Guid.Parse("88240a2c-8af2-10da-61b4-50627a3ef1a8");
        var client = IRocketsClient.Mock();
        client.GetRocket(rocketId, Any(), Any()).Returns(new RocketModel { Id = rocketId, Sn = "12345678901234", Type = RocketType.Falcon9 });
        client.GetRocketLaunchRecords(rocketId, Any())
              .Returns(new[] { new LaunchRecordModel { Id = launchRecordId, Partner = "SpaceX", Payload = "Satellites" } }.ToAsyncEnumerable());
        await using var context = await PageContext.Create(client.Object, TUnit.Core.TestContext.Current!.Execution.CancellationToken);

        var page = context.Render<ViewPage>(parameters => parameters.Add(z => z.Id, rocketId));

        await page.WaitForStateAsync(() => page.Markup.Contains("SpaceX", StringComparison.Ordinal));
        await page.Markup.Should().Contain("Rocket 12345678901234");
        await page.FindAll($"a[href='rockets/{rocketId}/launch-records/create']").Count.Should().BeEqualTo(1);
        await page.FindAll($"a[href='rockets/{rocketId}/launch-records/edit/{launchRecordId}']").Count.Should().BeEqualTo(1);
    }
}
