using Keryx;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests.Rockets;

/// <summary>
///     Optimistic concurrency of a rocket (ADR-0015): its model carries the version it was read at as its entity tag, and an edit or a delete
///     that sends a version that is no longer current answers PreconditionFailed. One that sends none overwrites, as before.
/// </summary>
public class RocketEntityTagTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_Read_A_Rocket_With_Its_Version()
    {
        var rocket = await SeedRocketAsync();

        var read = await GetAsync(rocket.Id);

        await read.Version.Should().NotBeEqualTo(Guid.Empty);
    }

    [Test]
    public async Task Should_Edit_A_Rocket_With_Its_Current_Version_And_Give_It_A_New_One()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);

        var edited = await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.AtlasV });

        var model = await Assert.That(edited.Value).IsTypeOf<RocketModel>();
        await model!.Type.Should().BeEqualTo(RocketType.AtlasV);
        await model.Version.Should().NotBeEqualTo(read.Version);
        await ( await GetAsync(rocket.Id) ).Version.Should().BeEqualTo(model.Version);
    }

    [Test]
    public async Task Should_Not_Edit_A_Rocket_With_A_Stale_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);
        await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.AtlasV });

        var stale = await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.FalconHeavy });

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
        await ( await GetAsync(rocket.Id) ).Type.Should().BeEqualTo(RocketType.AtlasV);
    }

    [Test]
    public async Task Should_Edit_A_Rocket_Without_A_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);
        await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.AtlasV });

        var edited = await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.FalconHeavy, IfMatch = null });

        await edited.Value.Should().BeOfType(typeof(RocketModel));
    }

    [Test]
    public async Task Should_Not_Patch_A_Rocket_With_A_Stale_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);
        await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.AtlasV });

        var stale = await SendAsync(
            new EditRocket.PatchRequest { Id = rocket.Id, IfMatch = read.Version }.ResetChanges() with { Type = RocketType.FalconHeavy }
        );

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
    }

    [Test]
    public async Task Should_Patch_A_Rocket_With_Its_Current_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);

        var patched = await SendAsync(
            new EditRocket.PatchRequest { Id = rocket.Id, IfMatch = read.Version }.ResetChanges() with { Type = RocketType.FalconHeavy }
        );

        var model = await Assert.That(patched.Value).IsTypeOf<RocketModel>();
        await model!.Version.Should().NotBeEqualTo(read.Version);
    }

    [Test]
    public async Task Should_Not_Delete_A_Rocket_With_A_Stale_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);
        await SendAsync(EditRocket.MapRequest(read) with { Type = RocketType.AtlasV });

        var stale = await SendAsync(new DeleteRocket.Request(rocket.Id) { IfMatch = read.Version });

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
        await ( await SendAsync(new GetRocket.Request(rocket.Id)) ).Value.Should().BeOfType(typeof(RocketModel));
    }

    [Test]
    public async Task Should_Delete_A_Rocket_With_Its_Current_Version()
    {
        var rocket = await SeedRocketAsync();
        var read = await GetAsync(rocket.Id);

        var deleted = await SendAsync(new DeleteRocket.Request(rocket.Id) { IfMatch = read.Version });

        await deleted.Value.Should().BeOfType(typeof(NoContent));
        await ( await SendAsync(new GetRocket.Request(rocket.Id)) ).Value.Should().BeOfType(typeof(NotFound));
    }

    private async Task<RocketModel> GetAsync(RocketId id) =>
        ( await Assert.That(( await SendAsync(new GetRocket.Request(id)) ).Value).IsTypeOf<RocketModel>() )!;

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, TestContext.CancellationToken);
    }

    private async Task<ReadyRocket> SeedRocketAsync()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocket = new ReadyRocket
        {
            Type = RocketType.Falcon9,
            SerialNumber = "12345678901234",
        };
        context.Add(rocket);

        await context.SaveChangesAsync(TestContext.CancellationToken);
        return rocket;
    }
}
