using Keryx;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests.LaunchRecords;

/// <summary>
///     Optimistic concurrency of a launch record (ADR-0015): its model carries the version it was read at as its entity tag, and an edit or a
///     delete that sends a version that is no longer current answers PreconditionFailed. One that sends none overwrites, as before.
/// </summary>
public class LaunchRecordEntityTagTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_Read_A_Launch_Record_With_Its_Version_Through_Its_Rocket_Too()
    {
        var record = await SeedLaunchRecordAsync();

        var read = await GetAsync(record.Id);
        var throughRocket = await Assert.That(
            ( await SendAsync(new GetRocketLaunchRecord.Request { Id = record.RocketId, LaunchRecordId = record.Id }) ).Value
        ).IsTypeOf<LaunchRecordModel>();

        await read.Version.Should().NotBeEqualTo(Guid.Empty);
        await throughRocket!.Version.Should().BeEqualTo(read.Version);
    }

    [Test]
    public async Task Should_Edit_A_Launch_Record_With_Its_Current_Version_And_Give_It_A_New_One()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);

        var edited = await SendAsync(Edit(read, record.RocketId) with { Partner = "edited" });

        var model = await Assert.That(edited.Value).IsTypeOf<LaunchRecordModel>();
        await model!.Partner.Should().BeEqualTo("edited");
        await model.Version.Should().NotBeEqualTo(read.Version);
    }

    [Test]
    public async Task Should_Not_Edit_A_Launch_Record_With_A_Stale_Version()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);
        await SendAsync(Edit(read, record.RocketId) with { Partner = "first" });

        var stale = await SendAsync(Edit(read, record.RocketId) with { Partner = "second" });

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
        await ( await GetAsync(record.Id) ).Partner.Should().BeEqualTo("first");
    }

    [Test]
    public async Task Should_Edit_A_Launch_Record_Without_A_Version()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);
        await SendAsync(Edit(read, record.RocketId) with { Partner = "first" });

        var edited = await SendAsync(Edit(read, record.RocketId) with { Partner = "second", IfMatch = null });

        await edited.Value.Should().BeOfType(typeof(LaunchRecordModel));
    }

    [Test]
    public async Task Should_Not_Patch_A_Launch_Record_With_A_Stale_Version()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);
        await SendAsync(Edit(read, record.RocketId) with { Partner = "first" });

        var stale = await SendAsync(new EditLaunchRecord.PatchRequest(record.Id) { IfMatch = read.Version }.ResetChanges() with { Partner = "second" });

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
    }

    [Test]
    public async Task Should_Not_Delete_A_Launch_Record_With_A_Stale_Version()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);
        await SendAsync(Edit(read, record.RocketId) with { Partner = "first" });

        var stale = await SendAsync(new DeleteLaunchRecord.Request(record.Id) { IfMatch = read.Version });

        await stale.Value.Should().BeOfType(typeof(PreconditionFailed));
        await ( await SendAsync(new GetLaunchRecord.Request(record.Id)) ).Value.Should().BeOfType(typeof(LaunchRecordModel));
    }

    [Test]
    public async Task Should_Delete_A_Launch_Record_With_Its_Current_Version()
    {
        var record = await SeedLaunchRecordAsync();
        var read = await GetAsync(record.Id);

        var deleted = await SendAsync(new DeleteLaunchRecord.Request(record.Id) { IfMatch = read.Version });

        await deleted.Value.Should().BeOfType(typeof(NoContent));
    }

    private static EditLaunchRecord.Request Edit(LaunchRecordModel model, RocketId rocketId) => EditLaunchRecord.MapRequest(model) with { RocketId = rocketId };

    private async Task<LaunchRecordModel> GetAsync(LaunchRecordId id) =>
        ( await Assert.That(( await SendAsync(new GetLaunchRecord.Request(id)) ).Value).IsTypeOf<LaunchRecordModel>() )!;

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, TestContext.CancellationToken);
    }

    private async Task<LaunchRecord> SeedLaunchRecordAsync()
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocket = new RocketFaker().UseSeed(1701).Generate();
        var record = new LaunchRecordFaker([rocket]).UseSeed(1702).Generate();
        context.Add(rocket);
        context.Add(record);

        await context.SaveChangesAsync(TestContext.CancellationToken);
        return record;
    }
}
