using Microsoft.Extensions.DependencyInjection;

using Sample.Core;
using Sample.Core.Domain;
using Sample.Minimal.Tests.Helpers;

namespace Sample.Minimal.Tests.Rockets;

public class RemoveRocketsTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Remove_Rocket()
    {
        var client = Client;
        var faker = new RocketFaker();
        var rocket = faker.Generate();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            z.Add(rocket);

            await z.SaveChangesAsync().ConfigureAwait(false);
        }

        await client.DeleteRocket(rocket.Id.Value, if_Match: NoHeader);

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.Should().BeEmpty();
    }

    [Test]
    public async Task Should_Answer_No_Content_For_A_Rocket_That_Is_Already_Gone()
    {
        var rocket = new RocketFaker().Generate();
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            z.Add(rocket);
            await z.SaveChangesAsync(TestContext.CancellationToken);
        }

        // a delete is idempotent: deleting again, or deleting what never was, answers as the first delete did
        await Client.DeleteRocket(rocket.Id.Value, if_Match: NoHeader);
        await Client.DeleteRocket(rocket.Id.Value, if_Match: NoHeader);
        await Client.DeleteRocket(Guid.NewGuid(), if_Match: NoHeader);

        await using var assertScope = ServiceProvider.CreateAsyncScope();
        await assertScope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.Should().BeEmpty();
    }

    private static readonly Faker Faker = new();
}
