using Keryx;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests.Rockets;

public class GetRocketLaunchRecordTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_Get_A_Launch_Record_Of_The_Rocket()
    {
        var (rocket, record) = await SeedLaunchRecord("12345678901234");

        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(
            new GetRocketLaunchRecord.Request { Id = rocket, LaunchRecordId = record.Id, },
            TestContext.CancellationToken
        );

        var response = await Assert.That(result.Value).IsTypeOf<LaunchRecordModel>();
        await response.Id.Should().BeEqualTo(record.Id);
        await response.Partner.Should().BeEqualTo("partner");
        await response.RocketSerialNumber.Should().BeEqualTo("12345678901234");
        await response.RocketType.Should().BeEqualTo(RocketType.Falcon9);
    }

    [Test]
    public async Task Should_Not_Get_A_Launch_Record_Of_Another_Rocket()
    {
        var (_, record) = await SeedLaunchRecord("12345678901234");
        var (otherRocket, _) = await SeedLaunchRecord("98765432109876");

        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(
            new GetRocketLaunchRecord.Request { Id = otherRocket, LaunchRecordId = record.Id, },
            TestContext.CancellationToken
        );

        await result.Value.Should().BeOfType(typeof(NotFound));
    }

    [Test]
    public async Task Should_Not_Get_A_Missing_Launch_Record()
    {
        var (rocket, _) = await SeedLaunchRecord("12345678901234");

        await using var scope = ServiceProvider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(
            new GetRocketLaunchRecord.Request { Id = rocket, LaunchRecordId = LaunchRecordId.Create(), },
            TestContext.CancellationToken
        );

        await result.Value.Should().BeOfType(typeof(NotFound));
    }

    private async Task<(RocketId Rocket, LaunchRecord Record)> SeedLaunchRecord(string serialNumber)
    {
        await using var seedScope = ServiceProvider.CreateAsyncScope();
        var context = seedScope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var clock = seedScope.ServiceProvider.GetRequiredService<IClock>();
        var rocket = new ReadyRocket { Id = RocketId.Create(), Type = RocketType.Falcon9, SerialNumber = serialNumber, };
        var record = new LaunchRecord
        {
            Partner = "partner",
            Payload = "geo-fence-ftl",
            RocketId = rocket.Id,
            ScheduledLaunchDate = clock.GetCurrentInstant().ToDateTimeOffset(),
            PayloadWeightKg = 100,
        };
        context.Add(rocket);
        context.Add(record);
        await context.SaveChangesAsync(TestContext.CancellationToken);
        return (rocket.Id, record);
    }
}
