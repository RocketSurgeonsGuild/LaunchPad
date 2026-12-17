using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Graphql.Tests.Helpers;

namespace Sample.Graphql.Tests.LaunchRecords;

public class ListLaunchRecordsTests : GraphQlWebAppFixtureTest
{
    [Test]
    public async Task Should_List_LaunchRecords()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            var rockets = faker.Generate(3);
            var records = new LaunchRecordFaker(rockets).Generate(10);
            z.AddRange(rockets);
            z.AddRange(records);
            await z.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.GetLaunchRecords.ExecuteAsync(
            cancellationToken: TestContext.CancellationToken);
        response.EnsureNoErrors();

        await response.Data!.LaunchRecords!.Nodes!.Count.Should().BeEqualTo(10);
    }


    [Test]
    public async Task Should_List_Specific_Kinds_Of_LaunchRecords()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            var rockets = faker.UseSeed(100).Generate(3);
            var records = new LaunchRecordFaker(rockets).UseSeed(100).Generate(10);
            z.AddRange(rockets);
            z.AddRange(records);
            await z.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.GetFilteredLaunchRecords.ExecuteAsync(RocketType.FalconHeavy,
            cancellationToken: TestContext.CancellationToken);
        response.EnsureNoErrors();

        await response.Data!.LaunchRecords!.Nodes!.Count.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_List_LaunchRecords_One_Page_At_A_Time()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var rockets = new RocketFaker().UseSeed(100).Generate(3);
            z.AddRange(rockets);
            z.AddRange(new LaunchRecordFaker(rockets).UseSeed(100).Generate(10));
            await z.SaveChangesAsync(TestContext.CancellationToken);
        }

        var all = await client.ListLaunchRecords.ExecuteAsync(null, 3, 4, TestContext.CancellationToken);
        var falconHeavy = await client.ListLaunchRecords.ExecuteAsync(RocketType.FalconHeavy, null, null, TestContext.CancellationToken);
        all.EnsureNoErrors();
        falconHeavy.EnsureNoErrors();

        await all.Data!.ListLaunchRecords.Items.Count.Should().BeEqualTo(2);
        await all.Data.ListLaunchRecords.TotalCount.Should().BeEqualTo(10);
        await falconHeavy.Data!.ListLaunchRecords.Items.Select(z => z.RocketType).Should().BeEquivalentTo([RocketType.FalconHeavy, RocketType.FalconHeavy, RocketType.FalconHeavy]);
    }

    private static readonly Faker Faker = new();
}
