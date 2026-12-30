using System.Net;
using Sample.BlazorServer.Tests.Helpers;
using Sample.Core.Models;
using Sample.Tests;

namespace Sample.BlazorServer.Tests;

/// <summary>
///     The pages are prerendered on the server, so a request for a page's address goes through the router, and the application's
///     <c>DomainPrimitiveRouteView</c> (a template of LaunchPad.Primitives) gives each page the strong IDs of its route.
/// </summary>
public class PageRouteTests : WebAppFixtureTest
{
    [Test]
    public async Task Shows_A_Rocket_And_Links_Its_Launches_To_Their_Forms()
    {
        var (rocketId, launchRecordId) = await CreateLaunchRecord();

        var page = await Get($"/rockets/{rocketId.Value}");

        await page.Should().Contain("Rocket 12345678901234");
        await page.Should().Contain($"href=\"/rockets/{rocketId.Value}/launch-records/create\"");
        await page.Should().Contain($"href=\"/rockets/{rocketId.Value}/launch-records/edit/{launchRecordId.Value}\"");
    }

    [Test]
    public async Task Shows_The_Edit_Form_Of_A_Rocket()
    {
        var (rocketId, _) = await CreateLaunchRecord();

        await ( await Get($"/rockets/edit/{rocketId.Value}") ).Should().Contain("value=\"12345678901234\"");
    }

    [Test]
    public async Task Shows_The_Delete_Form_Of_A_Rocket()
    {
        var (rocketId, _) = await CreateLaunchRecord();

        await ( await Get($"/rockets/delete/{rocketId.Value}") ).Should().Contain("12345678901234");
    }

    [Test]
    public async Task Shows_The_Form_That_Schedules_A_Launch()
    {
        var (rocketId, _) = await CreateLaunchRecord();

        await ( await Get($"/rockets/{rocketId.Value}/launch-records/create") ).Should().Contain("Schedule a launch");
    }

    [Test]
    public async Task Shows_The_Edit_Form_Of_A_Launch()
    {
        var (rocketId, launchRecordId) = await CreateLaunchRecord();

        await ( await Get($"/rockets/{rocketId.Value}/launch-records/edit/{launchRecordId.Value}") ).Should().Contain("value=\"SpaceX\"");
    }

    private async Task<string> Get(string path)
    {
        var response = await AlbaHost.Server.CreateClient().GetAsync(path, TestContext.CancellationToken);
        var content = await response.Content.ReadAsStringAsync(TestContext.CancellationToken);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
        return content;
    }

    private async Task<(RocketId RocketId, LaunchRecordId LaunchRecordId)> CreateLaunchRecord()
    {
        var rocketId = await SampleData.CreateRocket(AlbaHost.Services, "12345678901234", TestContext.CancellationToken);
        return (rocketId, await SampleData.CreateLaunchRecord(AlbaHost.Services, rocketId, TestContext.CancellationToken));
    }
}
