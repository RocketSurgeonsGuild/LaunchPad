using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Graphql.Tests.Helpers;

namespace Sample.Graphql.Tests.Rockets;

public class ListRocketsTests : GraphQlWebAppFixtureTest
{
    [Test]
    public async Task Should_List_Rockets()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            dbContext.AddRange(faker.Generate(10));

            await dbContext.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.GetRockets.ExecuteAsync(cancellationToken: TestContext.CancellationToken);
        response.EnsureNoErrors();

        await response.Data!.Rockets!.Nodes!.Count.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_Rockets()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            dbContext.AddRange(faker.UseSeed(100).Generate(10));

            await dbContext.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.GetFilteredRockets.ExecuteAsync(RocketType.AtlasV, TestContext.CancellationToken);
        response.EnsureNoErrors();

        await response.Data!.Rockets!.Nodes!.Count.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_List_Rockets_One_Page_At_A_Time()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            dbContext.AddRange(new RocketFaker().Generate(7));
            await dbContext.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.ListRockets.ExecuteAsync(null, 3, 3, TestContext.CancellationToken);
        response.EnsureNoErrors();

        var page = response.Data!.ListRockets;
        await page.Items.Count.Should().BeEqualTo(1);
        await page.Page.Should().BeEqualTo(3);
        await page.PageSize.Should().BeEqualTo(3);
        await page.TotalCount.Should().BeEqualTo(7);
    }

    [Test]
    public async Task Should_List_A_Page_Of_Specific_Kinds_Of_Rockets()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            dbContext.AddRange(new RocketFaker().UseSeed(100).Generate(10));
            await dbContext.SaveChangesAsync(TestContext.CancellationToken);
        }

        var response = await client.ListRockets.ExecuteAsync(RocketType.AtlasV, null, null, TestContext.CancellationToken);
        response.EnsureNoErrors();

        await response.Data!.ListRockets.TotalCount.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_Reject_A_Page_Size_Out_Of_Range()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();

        var response = await client.ListRockets.ExecuteAsync(null, null, 500, TestContext.CancellationToken);

        await response.Errors.Select(z => z.Code).Should().BeEquivalentTo(["BAD_USER_INPUT"]);
    }

    private static readonly Faker Faker = new();
}
