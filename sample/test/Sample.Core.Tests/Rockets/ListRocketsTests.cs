using Keryx;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests.Rockets;

public class ListRocketsTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_List_Rockets()
    {
        await Seed(10);
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListRockets.Request(null), TestContext.CancellationToken);

        var page = await Assert.That(result.Value).IsTypeOf<OffsetPage<RocketModel>>();
        await page!.Items.Should().HaveCount(10);
        await page.Page.Should().BeEqualTo(1);
        await page.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_Rockets_One_Page_At_A_Time()
    {
        await Seed(7);
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListRockets.Request(null, Page: 3, PageSize: 3), TestContext.CancellationToken);

        var page = await Assert.That(result.Value).IsTypeOf<OffsetPage<RocketModel>>();
        await page!.Items.Should().HaveCount(1);
        await page.Page.Should().BeEqualTo(3);
        await page.PageSize.Should().BeEqualTo(3);
        await page.TotalCount.Should().BeEqualTo(7);
    }

    [Test]
    public async Task Should_Answer_No_Rockets_For_A_Page_Far_Behind_The_Last()
    {
        await Seed(3);
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListRockets.Request(null, Page: int.MaxValue, PageSize: 100), TestContext.CancellationToken);

        var page = await Assert.That(result.Value).IsTypeOf<OffsetPage<RocketModel>>();
        await page!.Items.Should().BeEmpty();
        await page.Page.Should().BeEqualTo(int.MaxValue);
        await page.TotalCount.Should().BeEqualTo(3);
    }

    [Test]
    public async Task Should_Reject_A_Page_Size_Out_Of_Range()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListRockets.Request(null, PageSize: 500), TestContext.CancellationToken);

        await result.Value.Should().BeOfType(typeof(UnprocessableEntity));
    }

    private async Task Seed(int count)
    {
        await using var seedScope = ServiceProvider.CreateAsyncScope();
        var context = seedScope.ServiceProvider.GetRequiredService<RocketDbContext>();
        context.AddRange(new RocketFaker().Generate(count));
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
