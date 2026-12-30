using Keryx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Sample.Core;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;

namespace Sample.Tests;

/// <summary>
///     The rockets and launches the tests of the sample web applications start from, made through Sample.Core in a scope of the application's
///     services. Linked into each test project that uses it: TestSupport references no sample.
/// </summary>
internal static class SampleData
{
    /// <summary>When the launches <see cref="CreateLaunchRecord" /> makes are scheduled.</summary>
    public static readonly OffsetDateTime ScheduledLaunch = new(new(2027, 1, 15, 10, 30), Offset.Zero);

    /// <summary>Creates a Falcon 9 with <paramref name="serialNumber" />.</summary>
    public static async Task<RocketId> CreateRocket(IServiceProvider services, string serialNumber, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider
                                .GetRequiredService<IMediator>()
                                .Send(new CreateRocket.Request { SerialNumber = serialNumber, Type = RocketType.Falcon9 }, cancellationToken);
        return result.Value is CreateRocket.Response response ? response.Id : throw new InvalidOperationException($"The rocket was not created: {result.Value}");
    }

    /// <summary>Schedules a launch of <paramref name="rocketId" />: SpaceX's satellites, 1000 kg, at <see cref="ScheduledLaunch" />.</summary>
    public static async Task<LaunchRecordId> CreateLaunchRecord(IServiceProvider services, RocketId rocketId, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider
                                .GetRequiredService<IMediator>()
                                .Send(
                                     new CreateLaunchRecord.Request
                                     {
                                         RocketId = rocketId,
                                         Partner = "SpaceX",
                                         Payload = "Satellites",
                                         PayloadWeightKg = 1000,
                                         ScheduledLaunchDate = ScheduledLaunch,
                                     },
                                     cancellationToken
                                 );
        return result.Value is CreateLaunchRecord.Response response
            ? response.Id
            : throw new InvalidOperationException($"The launch record was not created: {result.Value}");
    }

    /// <summary>Saves <paramref name="count" /> generated rockets, and answers their serial numbers in order, the order the rockets are listed in.</summary>
    public static async Task<IReadOnlyList<string>> SeedRockets(IServiceProvider services, int count, CancellationToken cancellationToken)
    {
        await using (var scope = services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            dbContext.AddRange(new RocketFaker().Generate(count));
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await using (var scope = services.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            return await dbContext.Rockets.OrderBy(z => z.SerialNumber).Select(z => z.SerialNumber).ToListAsync(cancellationToken);
        }
    }
}
