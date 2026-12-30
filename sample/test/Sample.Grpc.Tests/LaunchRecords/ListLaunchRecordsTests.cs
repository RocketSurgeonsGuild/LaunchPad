using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Grpc.Tests.Helpers;
using Sample.Grpc.Tests.Validation;

using LR = Sample.Grpc.LaunchRecords;

namespace Sample.Grpc.Tests.LaunchRecords;

/// <summary>The launch records one page at a time, carried as a page message.</summary>
public class ListLaunchRecordsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_List_LaunchRecords()
    {
        var client = new LR.LaunchRecordsClient(AlbaHost.CreateGrpcChannel());
        await Seed();

        var response = await client.ListLaunchRecordsAsync(new ListLaunchRecordsRequest(), cancellationToken: TestContext.CancellationToken);

        await response.Items.Count.Should().BeEqualTo(10);
        await response.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_LaunchRecords()
    {
        var client = new LR.LaunchRecordsClient(AlbaHost.CreateGrpcChannel());
        await Seed(100);

        var response = await client.ListLaunchRecordsAsync(
            new() { RocketType = new() { Data = RocketType.FalconHeavy } },
            cancellationToken: TestContext.CancellationToken
        );

        await response.Items.Count.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_List_LaunchRecords_One_Page_At_A_Time()
    {
        var client = new LR.LaunchRecordsClient(AlbaHost.CreateGrpcChannel());
        await Seed();

        var response = await client.ListLaunchRecordsAsync(new() { Page = 3, PageSize = 4 }, cancellationToken: TestContext.CancellationToken);

        await response.Items.Count.Should().BeEqualTo(2);
        await response.Page.Should().BeEqualTo(3);
        await response.TotalCount.Should().BeEqualTo(10);
    }

    // Ten launch records of three rockets; with the seed 100, three of them are of a Falcon Heavy.
    private async Task Seed(int? seed = null)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocketFaker = new RocketFaker();
        if (seed is { } value) rocketFaker.UseSeed(value);
        var rockets = rocketFaker.Generate(3);
        var recordFaker = new LaunchRecordFaker(rockets);
        if (seed is { } same) recordFaker.UseSeed(same);
        context.AddRange(rockets);
        context.AddRange(recordFaker.Generate(10));
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
