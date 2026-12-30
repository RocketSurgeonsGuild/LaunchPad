using Grpc.Core;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Sample.Core.Domain;
using Sample.Grpc.Tests.Helpers;
using Sample.Grpc.Tests.Validation;

using CoreRocketType = Sample.Core.Domain.RocketType;
using GrpcRocketType = Sample.Grpc.RocketType;
using R = Sample.Grpc.Rockets;

namespace Sample.Grpc.Tests.Rockets;

/// <summary>
///     The proto-first service carries a rocket's version as its <c>Version</c> field, sent back as <c>IfMatch</c> (a stale one is
///     <see cref="StatusCode.Aborted" />), and the create operation's idempotency key as <c>IdempotencyKey</c>; an empty field is none.
/// </summary>
public class RocketEntityTagTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Not_Edit_A_Rocket_With_A_Stale_Version()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        var rocket = await SeedRocketAsync();
        var read = await client.GetRocketsAsync(new GetRocketRequest { Id = rocket.Id.ToString() }, cancellationToken: TestContext.CancellationToken);
        var edited = await client.EditRocketAsync(Edit(read, GrpcRocketType.AtlasV), cancellationToken: TestContext.CancellationToken);

        Func<Task> stale = async () => await client.EditRocketAsync(Edit(read, GrpcRocketType.FalconHeavy), cancellationToken: TestContext.CancellationToken);
        var e = await stale.Should().Throw<RpcException>();

        await read.Version.Should().BeEqualTo(rocket.Version.ToString());
        await edited.Version.Should().NotBeEqualTo(read.Version);
        await e.Status.StatusCode.Should().BeEqualTo(StatusCode.Aborted);
    }

    [Test]
    public async Task Should_Edit_A_Rocket_Without_A_Version()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        var rocket = await SeedRocketAsync();
        var read = await client.GetRocketsAsync(new GetRocketRequest { Id = rocket.Id.ToString() }, cancellationToken: TestContext.CancellationToken);
        await client.EditRocketAsync(Edit(read, GrpcRocketType.AtlasV), cancellationToken: TestContext.CancellationToken);

        var edited = await client.EditRocketAsync(Edit(read, GrpcRocketType.FalconHeavy, ifMatch: ""), cancellationToken: TestContext.CancellationToken);

        await edited.Type.Should().BeEqualTo(GrpcRocketType.FalconHeavy);
    }

    [Test]
    public async Task Should_Create_One_Rocket_For_Two_Requests_With_The_Same_Key()
    {
        var client = new R.RocketsClient(AlbaHost.CreateGrpcChannel());
        var request = new CreateRocketRequest { SerialNumber = "12345678901234", Type = GrpcRocketType.Falcon9, IdempotencyKey = "create-rocket-1" };

        var first = await client.CreateRocketAsync(request, cancellationToken: TestContext.CancellationToken);
        var second = await client.CreateRocketAsync(request, cancellationToken: TestContext.CancellationToken);

        await second.Id.Should().BeEqualTo(first.Id);
        await using var scope = ServiceProvider.CreateAsyncScope();
        await ( await scope.ServiceProvider.GetRequiredService<RocketDbContext>().Rockets.CountAsync(TestContext.CancellationToken) ).Should().BeEqualTo(1);
    }

    private static UpdateRocketRequest Edit(RocketModel model, GrpcRocketType type, string? ifMatch = null) =>
        new() { Id = model.Id, SerialNumber = model.Sn, Type = type, IfMatch = ifMatch ?? model.Version };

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
