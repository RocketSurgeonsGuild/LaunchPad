using Google.Protobuf.WellKnownTypes;

using Grpc.Core;

using Sample.Testing;

using LR = Sample.Grpc.LaunchRecords;
using R = Sample.Grpc.Rockets;

namespace Sample.Grpc.Tests;

/// <summary>
///     The sample's services answer over gRPC, through the client a consumer generates from their <c>.proto</c>, and the mapping the sample writes
///     by hand works: the page of a list and its filter, the dates, and the failures. What LaunchPad does over gRPC is proved by its functional tests.
/// </summary>
public class SmokeTests : WebAppFixtureTest<Program>
{
    [Test]
    public async Task Should_Create_A_Rocket_And_Read_It()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());

        var created = await CreateRocket(client, "12345678901234");
        var rocket = await client.GetRocketsAsync(new GetRocketRequest { Id = created.Id }, cancellationToken: TestContext.CancellationToken);

        await rocket.Type.Should().BeEqualTo(RocketType.Falcon9);
        await rocket.Sn.Should().BeEqualTo("12345678901234");
    }

    [Test]
    public async Task Should_List_A_Page_Of_Rockets()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        foreach (var number in (string[])["11111111111111", "22222222222222", "33333333333333"]) await CreateRocket(client, number);

        var page = await client.ListRocketsAsync(new ListRocketsRequest { Page = 2, PageSize = 2 }, cancellationToken: TestContext.CancellationToken);

        await page.Items.Select(rocket => rocket.Sn).Should().BeEquivalentTo(["33333333333333"]);
        await (page.Page, page.PageSize, page.TotalCount).Should().BeEqualTo((2, 2, 3L));
    }

    [Test]
    public async Task Should_Create_A_LaunchRecord_And_Read_It()
    {
        var channel = AlbaHost.CreateGrpcChannel();
        var rocket = await CreateRocket(new(channel), "12345678901234");
        var client = new LR.LaunchRecordsClient(channel);
        var scheduled = Timestamp.FromDateTimeOffset(new(2031, 4, 12, 9, 30, 0, TimeSpan.Zero));

        var created = await client.CreateLaunchRecordAsync(
            new CreateLaunchRecordRequest { Partner = "partner", Payload = "geo-fence-ftl", RocketId = rocket.Id, ScheduledLaunchDate = scheduled, PayloadWeightKg = 100 },
            cancellationToken: TestContext.CancellationToken
        );
        var record = await client.GetLaunchRecordsAsync(new() { Id = created.Id }, cancellationToken: TestContext.CancellationToken);

        await record.Partner.Should().BeEqualTo("partner");
        await record.Payload.Should().BeEqualTo("geo-fence-ftl");
        await record.RocketSerialNumber.Should().BeEqualTo("12345678901234");
        await record.ScheduledLaunchDate.Should().BeEqualTo(scheduled);
    }

    [Test]
    public async Task Should_Edit_List_And_Delete_A_LaunchRecord()
    {
        var channel = AlbaHost.CreateGrpcChannel();
        var rocket = await CreateRocket(new(channel), "12345678901234");
        var client = new LR.LaunchRecordsClient(channel);
        var scheduled = Timestamp.FromDateTimeOffset(new(2031, 4, 12, 9, 30, 0, TimeSpan.Zero));
        var launched = Timestamp.FromDateTimeOffset(new(2031, 4, 13, 10, 45, 0, TimeSpan.Zero));
        var created = await client.CreateLaunchRecordAsync(
            new CreateLaunchRecordRequest { Partner = "partner", Payload = "geo-fence-ftl", RocketId = rocket.Id, ScheduledLaunchDate = scheduled, PayloadWeightKg = 100 },
            cancellationToken: TestContext.CancellationToken
        );

        var edited = await client.EditLaunchRecordAsync(
            new UpdateLaunchRecordRequest { Id = created.Id, Partner = "other", Payload = "geo-fence-ftl", RocketId = rocket.Id, ScheduledLaunchDate = scheduled, ActualLaunchDate = new() { Data = launched }, PayloadWeightKg = 100 },
            cancellationToken: TestContext.CancellationToken
        );
        // without a page or its size
        var ofFalcon9 = await List(RocketType.Falcon9);
        var ofAtlasV = await List(RocketType.AtlasV);
        await client.DeleteLaunchRecordAsync(new() { Id = created.Id }, cancellationToken: TestContext.CancellationToken);

        await (edited.Partner, edited.ActualLaunchDate.Data).Should().BeEqualTo(("other", launched));
        await ofFalcon9.Items.Select(static record => record.Id).Should().BeEquivalentTo([created.Id]);
        await (ofFalcon9.Page, ofFalcon9.PageSize).Should().BeEqualTo((1, 10));
        await ofAtlasV.Items.Should().BeEmpty();
        await ( await List(RocketType.Falcon9) ).Items.Should().BeEmpty();

        async Task<ListLaunchRecordsResponse> List(RocketType type) => await client.ListLaunchRecordsAsync(
            new() { RocketType = new() { Data = type } },
            cancellationToken: TestContext.CancellationToken
        );
    }

    [Test]
    public async Task Should_Delete_A_Rocket()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        var created = await CreateRocket(client, "12345678901234");

        await client.DeleteRocketAsync(new() { Id = created.Id }, cancellationToken: TestContext.CancellationToken);
        Func<Task> get = async () => await client.GetRocketsAsync(new GetRocketRequest { Id = created.Id }, cancellationToken: TestContext.CancellationToken);

        await ( await get.Should().Throw<RpcException>() ).Status.StatusCode.Should().BeEqualTo(StatusCode.NotFound);
    }

    // An empty or malformed ID maps to the default ID, which the operation rejects.
    [Test]
    [Arguments("")]
    [Arguments("not-a-guid")]
    [Arguments("00000000-0000-0000-0000-000000000000")]
    public async Task Should_Answer_A_Rejected_Request_With_Its_Failures(string id)
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());

        Func<Task> get = async () => await client.GetRocketsAsync(new GetRocketRequest { Id = id }, cancellationToken: TestContext.CancellationToken);
        var error = await get.Should().Throw<RpcException>();

        await error.Status.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
        await error.Status.Detail.Should().StartWith("One or more validation errors occurred.\nId: ");
        await error.Trailers.GetValue("case").Should().BeEqualTo("UnprocessableEntity");
        await error.Trailers.GetValueBytes("validation-failures-bin").Should().NotBeNull();
    }

    [Test]
    public async Task Should_Answer_Another_Failure_With_Its_Status()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        await CreateRocket(client, "12345678901234");

        Func<Task> again = async () => await CreateRocket(client, "12345678901234");
        var error = await again.Should().Throw<RpcException>();

        await error.Status.StatusCode.Should().BeEqualTo(StatusCode.FailedPrecondition);
        await error.Status.Detail.Should().BeEqualTo("A Rocket already exists with that serial number!");
    }

    private async Task<CreateRocketResponse> CreateRocket(R.RocketsClient client, string serialNumber) => await client.CreateRocketAsync(
        new CreateRocketRequest { Type = RocketType.Falcon9, SerialNumber = serialNumber },
        cancellationToken: TestContext.CancellationToken
    );
}
