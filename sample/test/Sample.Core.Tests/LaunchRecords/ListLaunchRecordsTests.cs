using Keryx;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Serilog.Events;

namespace Sample.Core.Tests.LaunchRecords;

public class ListLaunchRecordsTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_List_LaunchRecords()
    {
        await Seed(10);
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListLaunchRecords.Request(null), TestContext.CancellationToken);

        var page = await Assert.That(result.Value).IsTypeOf<OffsetPage<LaunchRecordModel>>();
        await page!.Items.Should().HaveCount(10);
        await page.TotalCount.Should().BeEqualTo(10);
    }

    [Test]
    public async Task Should_List_LaunchRecords_One_Page_At_A_Time()
    {
        await Seed(10);
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var first = await mediator.Send(new ListLaunchRecords.Request(null, Page: 1, PageSize: 4), TestContext.CancellationToken);
        var last = await mediator.Send(new ListLaunchRecords.Request(null, Page: 3, PageSize: 4), TestContext.CancellationToken);

        var firstPage = await Assert.That(first.Value).IsTypeOf<OffsetPage<LaunchRecordModel>>();
        var lastPage = await Assert.That(last.Value).IsTypeOf<OffsetPage<LaunchRecordModel>>();
        await firstPage!.Items.Should().HaveCount(4);
        await lastPage!.Items.Should().HaveCount(2);
        await lastPage.TotalCount.Should().BeEqualTo(10);
        // The pages don't overlap: the order is stable.
        await firstPage.Items.Select(z => z.Id).Intersect(lastPage.Items.Select(z => z.Id)).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Reject_A_Page_Out_Of_Range()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListLaunchRecords.Request(null, Page: 0), TestContext.CancellationToken);

        await result.Value.Should().BeOfType(typeof(UnprocessableEntity));
    }

    private async Task Seed(int count)
    {
        await using var seedScope = ServiceProvider.CreateAsyncScope();
        var context = seedScope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rockets = new RocketFaker().Generate(3);
        context.AddRange(rockets);
        context.AddRange(new LaunchRecordFaker(rockets).Generate(count));
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
