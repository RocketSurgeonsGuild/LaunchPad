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

    private async Task Seed(int count)
    {
        await using var seedScope = ServiceProvider.CreateAsyncScope();
        var context = seedScope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rockets = new RocketFaker().UseSeed(1701).Generate(3);
        context.AddRange(rockets);
        context.AddRange(new LaunchRecordFaker(rockets).UseSeed(1702).Generate(count));
        await context.SaveChangesAsync(TestContext.CancellationToken);
    }
}
