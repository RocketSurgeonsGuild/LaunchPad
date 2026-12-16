using System.Net;
using Keryx;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Sample.BlazorServer.Tests.Helpers;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;

namespace Sample.BlazorServer.Tests;

/// <summary>
///     The pages are prerendered on the server, so a request for a page's address goes through the router: it gives each page the ids of
///     its route, which are <see cref="Guid" />s.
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
        await using var scope = AlbaHost.Services.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var rocket = await mediator.Send(new CreateRocket.Request { SerialNumber = "12345678901234", Type = RocketType.Falcon9 }, TestContext.CancellationToken);
        var rocketId = rocket.Value is CreateRocket.Response created ? created.Id : throw new InvalidOperationException($"The rocket was not created: {rocket.Value}");
        var launchRecord = await mediator.Send(
            new CreateLaunchRecord.Request
            {
                RocketId = rocketId,
                Partner = "SpaceX",
                Payload = "Satellites",
                PayloadWeightKg = 1000,
                ScheduledLaunchDate = new(new(2027, 1, 15, 10, 30), Offset.Zero),
            },
            TestContext.CancellationToken
        );
        return launchRecord.Value is CreateLaunchRecord.Response response
            ? (rocketId, response.Id)
            : throw new InvalidOperationException($"The launch record was not created: {launchRecord.Value}");
    }
}
