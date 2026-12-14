using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Graphql.Tests.Helpers;

namespace Sample.Graphql.Tests.LaunchRecords;

public class RemoveLaunchRecordsTests : GraphQlWebAppFixtureTest
{
    private static readonly Faker Faker = new();

    [Test]
    public async Task Should_Remove_LaunchRecord()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        LaunchRecordId id;
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            var rocket = faker.Generate();
            var record = new LaunchRecordFaker(new[] { rocket }.ToList()).Generate();
            z.Add(rocket);
            z.Add(record);

            await z.SaveChangesAsync(TestContext.CancellationToken);
            id = record.Id;
        }

        var response = await client.DeleteLaunchRecord.ExecuteAsync(new DeleteLaunchRecordRequest { Id = id.ToString() },
            cancellationToken: TestContext.CancellationToken);
        response.EnsureNoErrors();

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().LaunchRecords.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Answer_The_Same_For_A_LaunchRecord_That_Is_Already_Gone()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        LaunchRecordId id;
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var rocket = new RocketFaker().Generate();
            var record = new LaunchRecordFaker(new[] { rocket }.ToList()).Generate();
            z.Add(rocket);
            z.Add(record);
            await z.SaveChangesAsync(TestContext.CancellationToken);
            id = record.Id;
        }

        // a delete is idempotent: deleting again, or deleting what never was, answers as the first delete did
        foreach (var target in new[] { id, id, LaunchRecordId.Create() })
        {
            var response = await client.DeleteLaunchRecord.ExecuteAsync(new DeleteLaunchRecordRequest { Id = target.ToString() }, TestContext.CancellationToken);
            response.EnsureNoErrors();
            await response.Data!.DeleteLaunchRecord.Should().BeTrue();
        }

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().LaunchRecords.Should().BeEmpty();
    }
}
