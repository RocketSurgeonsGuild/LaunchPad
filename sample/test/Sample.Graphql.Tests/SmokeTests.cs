using Microsoft.Extensions.DependencyInjection;

using NodaTime;

using Sample.Graphql.Tests.Helpers;

namespace Sample.Graphql.Tests;

/// <summary>
///     The sample's schema answers through the client a consumer generates from it: the generated mutations, Hot Chocolate's own connections over
///     the database, and the queries and errors the sample writes by hand. What LaunchPad does over GraphQL is proved by its functional tests.
/// </summary>
public class SmokeTests : GraphQlWebAppFixtureTest
{
    private IRocketClient Client => ServiceProvider.GetRequiredService<IRocketClient>();

    [Test]
    public async Task Should_Create_A_Rocket_And_Read_It()
    {
        var id = await CreateRocket("12345678901234", RocketType.Falcon9);

        var response = await Client.GetRocket.ExecuteAsync(id, TestContext.CancellationToken);

        response.EnsureNoErrors();
        var rocket = response.Data!.Rockets!.Nodes!.Single();
        await (rocket.Id, rocket.SerialNumber, rocket.Type).Should().BeEqualTo((id, "12345678901234", RocketType.Falcon9));
    }

    [Test]
    public async Task Should_Create_A_LaunchRecord_And_Read_It()
    {
        var rocket = await CreateRocket("12345678901234", RocketType.Falcon9);
        var scheduled = new OffsetDateTime(new(2031, 4, 12, 9, 30), Offset.Zero);
        var created = await Client.CreateLaunchRecord.ExecuteAsync(
            new CreateLaunchRecordRequest { Partner = "partner", Payload = "geo-fence-ftl", RocketId = rocket, ScheduledLaunchDate = scheduled, PayloadWeightKg = 100 },
            TestContext.CancellationToken
        );
        created.EnsureNoErrors();

        var response = await Client.GetLaunchRecord.ExecuteAsync(created.Data!.CreateLaunchRecord.Id, TestContext.CancellationToken);

        response.EnsureNoErrors();
        var record = response.Data!.LaunchRecords!.Nodes!.Single();
        await (record.Partner, record.Payload, record.Rocket.SerialNumber).Should().BeEqualTo(("partner", "geo-fence-ftl", "12345678901234"));
        await record.ScheduledLaunchDate.Should().BeEqualTo(scheduled);
    }

    [Test]
    public async Task Should_Filter_The_Rockets()
    {
        await CreateRocket("11111111111111", RocketType.Falcon9);
        var atlas = await CreateRocket("22222222222222", RocketType.AtlasV);

        var response = await Client.GetFilteredRockets.ExecuteAsync(RocketType.AtlasV, TestContext.CancellationToken);

        response.EnsureNoErrors();
        await response.Data!.Rockets!.Nodes!.Select(rocket => rocket.Id).Should().BeEquivalentTo([atlas]);
    }

    [Test]
    public async Task Should_List_A_Page_Of_One_Kind_Of_Rockets()
    {
        foreach (var number in (string[])["11111111111111", "22222222222222", "33333333333333"]) await CreateRocket(number, RocketType.Falcon9);
        await CreateRocket("44444444444444", RocketType.AtlasV);

        var response = await Client.ListRockets.ExecuteAsync(RocketType.Falcon9, 2, 2, TestContext.CancellationToken);

        response.EnsureNoErrors();
        var page = response.Data!.ListRockets;
        await page.Items.Select(rocket => rocket.Sn).Should().BeEquivalentTo(["33333333333333"]);
        await (page.Page, page.PageSize, page.TotalCount).Should().BeEqualTo((2, 2, 3L));
    }

    [Test]
    public async Task Should_List_And_Delete_A_LaunchRecord()
    {
        var rocket = await CreateRocket("12345678901234", RocketType.AtlasV);
        var created = await Client.CreateLaunchRecord.ExecuteAsync(
            new CreateLaunchRecordRequest { Partner = "partner", Payload = "geo-fence-ftl", RocketId = rocket, ScheduledLaunchDate = new(new(2031, 4, 12, 9, 30), Offset.Zero), PayloadWeightKg = 100 },
            TestContext.CancellationToken
        );
        created.EnsureNoErrors();

        var page = await Client.ListLaunchRecords.ExecuteAsync(RocketType.AtlasV, null, null, TestContext.CancellationToken);
        var other = await Client.ListLaunchRecords.ExecuteAsync(RocketType.Falcon9, null, null, TestContext.CancellationToken);
        var deleted = await Client.DeleteLaunchRecord.ExecuteAsync(new DeleteLaunchRecordRequest { Id = created.Data!.CreateLaunchRecord.Id }, TestContext.CancellationToken);
        var left = await Client.ListLaunchRecords.ExecuteAsync(null, null, null, TestContext.CancellationToken);

        page.EnsureNoErrors();
        var record = page.Data!.ListLaunchRecords.Items.Single();
        await (record.Id, record.Partner, record.RocketType).Should().BeEqualTo((created.Data.CreateLaunchRecord.Id, "partner", RocketType.AtlasV));
        await (page.Data.ListLaunchRecords.Page, page.Data.ListLaunchRecords.PageSize).Should().BeEqualTo((1, 10));
        await other.Data!.ListLaunchRecords.Items.Should().BeEmpty();
        deleted.EnsureNoErrors();
        await deleted.Data!.DeleteLaunchRecord.Should().BeTrue();
        await left.Data!.ListLaunchRecords.Items.Should().BeEmpty();
    }

    /// <summary>The first field is written by hand, the second is generated.</summary>
    [Test]
    public async Task Should_Answer_A_Failure_With_Its_Code()
    {
        await CreateRocket("12345678901234", RocketType.Falcon9);

        var page = await Client.ListRockets.ExecuteAsync(null, null, 500, TestContext.CancellationToken);
        var again = await Client.CreateRocket.ExecuteAsync(new CreateRocketRequest { Type = RocketType.Falcon9, SerialNumber = "12345678901234" }, TestContext.CancellationToken);

        await page.Errors.Select(error => error.Code).Should().BeEquivalentTo(["BAD_USER_INPUT"]);
        await again.Errors.Select(error => (error.Code, error.Message)).Should().BeEquivalentTo([("CONFLICT", "A Rocket already exists with that serial number!")]);
    }

    private async Task<string> CreateRocket(string serialNumber, RocketType type)
    {
        var response = await Client.CreateRocket.ExecuteAsync(new CreateRocketRequest { Type = type, SerialNumber = serialNumber }, TestContext.CancellationToken);
        response.EnsureNoErrors();
        return response.Data!.CreateRocket.Id;
    }
}
