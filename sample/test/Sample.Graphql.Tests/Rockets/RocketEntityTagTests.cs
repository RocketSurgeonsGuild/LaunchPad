using Microsoft.Extensions.DependencyInjection;

using Sample.Core.Domain;
using Sample.Graphql.Tests.Helpers;

using CoreRocketType = Sample.Core.Domain.RocketType;
using GraphQlRocketType = Sample.Graphql.Tests.RocketType;

namespace Sample.Graphql.Tests.Rockets;

/// <summary>
///     The generated mutations carry a rocket's version as <c>version</c>, sent back as <c>ifMatch</c>: a stale one answers the
///     <c>PRECONDITION_FAILED</c> error.
/// </summary>
public class RocketEntityTagTests : GraphQlWebAppFixtureTest
{
    [Test]
    public async Task Should_Not_Edit_A_Rocket_With_A_Stale_Version()
    {
        var client = ServiceProvider.GetRequiredService<IRocketClient>();
        var rocket = await SeedRocketAsync();

        var edited = await client.UpdateRocket.ExecuteAsync(Edit(rocket, GraphQlRocketType.AtlasV), TestContext.CancellationToken);
        var stale = await client.UpdateRocket.ExecuteAsync(Edit(rocket, GraphQlRocketType.FalconHeavy), TestContext.CancellationToken);

        edited.EnsureNoErrors();
        await edited.Data!.EditRocket.Version.Should().NotBeEqualTo(rocket.Version);
        await stale.Errors.Single().Code.Should().BeEqualTo("PRECONDITION_FAILED");
    }

    private static EditRocketRequest Edit(ReadyRocket rocket, GraphQlRocketType type) =>
        new() { Id = rocket.Id.ToString(), SerialNumber = rocket.SerialNumber, Type = type, IfMatch = rocket.Version };

    private async Task<ReadyRocket> SeedRocketAsync()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocket = new ReadyRocket { Type = CoreRocketType.Falcon9, SerialNumber = "12345678901234" };
        context.Add(rocket);
        await context.SaveChangesAsync(TestContext.CancellationToken);
        return rocket;
    }
}
