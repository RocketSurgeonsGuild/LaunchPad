using Microsoft.Extensions.DependencyInjection;

using NodaTime;

using Sample.Core.Domain;
using Sample.Restful.Tests.Helpers;

using RocketType = Sample.Core.Domain.RocketType;

namespace Sample.Restful.Tests.LaunchRecords;

public class CreateLaunchRecordTests : WebAppFixtureTest
{
    [Test]
    public async Task Should_Create_A_LaunchRecord()
    {
        var client = Client;
        var clock = ServiceProvider.GetRequiredService<IClock>();
        var rocket = new ReadyRocket
        {
            Type = RocketType.Falcon9,
            SerialNumber = "12345678901234"
        };
        await using (var scope = ServiceProvider.CreateAsyncScope())
        {
            var z = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
            z.Add(rocket);

            await z.SaveChangesAsync();
        }

        var response = await client.CreateLaunchRecord(
            new CreateLaunchRecordRequest
            {
                Partner = "partner",
                Payload = "geo-fence-ftl",
                RocketId = rocket.Id.Value,
                ScheduledLaunchDate = clock.GetCurrentInstant().ToDateTimeOffset(),
                PayloadWeightKg = 100,
            },
            idempotency_Key: NoHeader
        );

        await response.Id.Should().NotBeEqualTo(Guid.Empty);
    }

    private static readonly Faker Faker = new();
}
