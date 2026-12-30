using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Sample.Core.Domain;

namespace Sample.Core.Tests;

/// <summary>
///     What the samples' database looks like on SQLite: the tables of the entity configurations, and dates as numbers, which SQLite can compare
///     and sort.
/// </summary>
public class RocketDbContextTests : HandleTestHostBase
{
    private static readonly DateTimeOffset _scheduled = new(2026, 11, 1, 10, 30, 0, 250, TimeSpan.FromHours(-5));

    [Test]
    public async Task Should_Create_The_Tables_Of_The_Configurations()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();

        await Verify(scope.ServiceProvider.GetRequiredService<RocketDbContext>().Database.GenerateCreateScript(), "sql");
    }

    [Test]
    public async Task Should_Store_And_Read_Dates()
    {
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var rocket = new ReadyRocket { Type = RocketType.Falcon9, SerialNumber = "12345678901234" };
            context.Add(rocket);
            context.Add(new LaunchRecord { Rocket = rocket, RocketId = rocket.Id, Partner = "later", ScheduledLaunchDate = _scheduled.AddHours(1), ActualLaunchDate = _scheduled });
            context.Add(new LaunchRecord { Rocket = rocket, RocketId = rocket.Id, Partner = "sooner", ScheduledLaunchDate = _scheduled });
            await context.SaveChangesAsync(TestContext.CancellationToken);
        }

        await using var other = ServiceProvider.CreateAsyncScope();
        var database = other.ServiceProvider.GetRequiredService<RocketDbContext>();
        var records = await database.LaunchRecords.OrderBy(record => record.ScheduledLaunchDate).ToListAsync(TestContext.CancellationToken);
        await records.Select(record => (record.Partner, record.ScheduledLaunchDate, record.ActualLaunchDate)).Should().BeEquivalentTo(
            [("sooner", _scheduled, (DateTimeOffset?)null), ("later", _scheduled.AddHours(1), _scheduled)],
            CollectionOrdering.Matching
        );
        // The number itself: a database made with an earlier version has it.
        await ( await database.Database.SqlQueryRaw<long>("SELECT ScheduledLaunchDate AS Value FROM LaunchRecords ORDER BY Value").ToListAsync(TestContext.CancellationToken) )
           .Should().BeEquivalentTo([1309268496389121748, 1309268570117121748], CollectionOrdering.Matching);
    }
}
