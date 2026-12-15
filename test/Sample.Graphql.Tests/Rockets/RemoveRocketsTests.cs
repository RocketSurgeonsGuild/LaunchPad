using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Graphql.Tests.Helpers;

namespace Sample.Graphql.Tests.Rockets;

public class RemoveRocketsTests : GraphQlWebAppFixtureTest
{
    private static readonly Faker Faker = new();

    [Test]
    public async Task Should_Remove_Rocket()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        RocketId id;
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var faker = new RocketFaker();
            var rocket = faker.Generate();
            z.Add(rocket);

            await z.SaveChangesAsync(TestContext.CancellationToken);
            id = rocket.Id;
        }

        await client.DeleteRocket.ExecuteAsync(new DeleteRocketRequest { Id = id.ToString() }, TestContext.CancellationToken);

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Answer_The_Same_For_A_Rocket_That_Is_Already_Gone()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        RocketId id;
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            var rocket = new RocketFaker().Generate();
            z.Add(rocket);
            await z.SaveChangesAsync(TestContext.CancellationToken);
            id = rocket.Id;
        }

        // a delete is idempotent: deleting again, or deleting what never was, answers as the first delete did
        foreach (var target in new[] { id, id, RocketId.Create() })
        {
            var response = await client.DeleteRocket.ExecuteAsync(new DeleteRocketRequest { Id = target.ToString() }, TestContext.CancellationToken);
            response.EnsureNoErrors();
            await response.Data!.DeleteRocket.Should().BeTrue();
        }

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.Should().BeEmpty();
    }
}
