using Grpc.Core;

using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Grpc.Tests.Helpers;
using Sample.Grpc.Tests.Validation;

using R = Sample.Grpc.Rockets;

namespace Sample.Grpc.Tests.Rockets;

/// <summary>The rockets one page at a time, carried as a page message.</summary>
public class ListRocketsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_List_Rockets()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        await Seed(new RocketFaker().Generate(10));

        var response = await client.ListRocketsAsync(new ListRocketsRequest(), cancellationToken: TestContext.CancellationToken);

        await response.Items.Count.Should().BeEqualTo(10);
        await response.Page.Should().BeEqualTo(1);
        await response.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Specific_Kinds_Of_Rockets()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        await Seed(new RocketFaker().UseSeed(100).Generate(10));

        var response = await client.ListRocketsAsync(
            new ListRocketsRequest { RocketType = new NullableRocketType { Data = RocketType.AtlasV } },
            cancellationToken: TestContext.CancellationToken
        );

        await response.Items.Count.Should().BeEqualTo(5);
    }

    [Test]
    public async Task Should_List_Rockets_One_Page_At_A_Time()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        await Seed(new RocketFaker().Generate(7));

        var response = await client.ListRocketsAsync(new ListRocketsRequest { Page = 3, PageSize = 3 }, cancellationToken: TestContext.CancellationToken);

        await response.Items.Count.Should().BeEqualTo(1);
        await response.Page.Should().BeEqualTo(3);
        await response.PageSize.Should().BeEqualTo(3);
        await response.TotalCount.Should().BeEqualTo(7);
    }

    [Test]
    public async Task Should_Reject_A_Page_Size_Out_Of_Range()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());

        async Task Action() => await client.ListRocketsAsync(new ListRocketsRequest { PageSize = 500 }, cancellationToken: TestContext.CancellationToken);

        var exception = await ( (Func<Task>)Action ).Should().Throw<RpcException>();
        await exception.Status.StatusCode.Should().BeEqualTo(StatusCode.InvalidArgument);
    }

    private async Task Seed(IEnumerable<ReadyRocket> rockets)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        context.AddRange(rockets);
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
