using Keryx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Rocket.Surgery.LaunchPad.Foundation;
using Sample.Core.Domain;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests;

/// <summary>
///     Idempotency keys of the create operations (ADR-0016): a create sent again with its key is answered with the first answer and creates
///     nothing, and a key sent again with a different request is UnprocessableEntity. The host's default store is HybridCache.
/// </summary>
public class IdempotencyKeyTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    public async Task Should_Create_One_Rocket_For_Two_Requests_With_The_Same_Key()
    {
        var request = new CreateRocket.Request { SerialNumber = "12345678901234", Type = RocketType.Falcon9, IdempotencyKey = "create-rocket-1" };

        var first = await SendAsync(request);
        var second = await SendAsync(request);

        var created = await Assert.That(first.Value).IsTypeOf<CreateRocket.Response>();
        // replayed, where running the handler again would answer Conflict for the serial number it already created
        await second.Value.Should().BeEqualTo(created);
        await ( await CountAsync(context => context.Rockets) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Answer_UnprocessableEntity_For_A_Rocket_Key_Sent_With_A_Different_Request()
    {
        await SendAsync(new CreateRocket.Request { SerialNumber = "12345678901234", Type = RocketType.Falcon9, IdempotencyKey = "create-rocket-2" });

        var reused = await SendAsync(new CreateRocket.Request { SerialNumber = "43210987654321", Type = RocketType.Falcon9, IdempotencyKey = "create-rocket-2" });

        await reused.Value.Should().BeOfType(typeof(UnprocessableEntity));
        await ( await CountAsync(context => context.Rockets) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Create_A_Rocket_For_Each_Request_Without_A_Key()
    {
        await SendAsync(new CreateRocket.Request { SerialNumber = "12345678901234", Type = RocketType.Falcon9 });

        var second = await SendAsync(new CreateRocket.Request { SerialNumber = "12345678901234", Type = RocketType.Falcon9 });

        await second.Value.Should().BeOfType(typeof(Conflict));
    }

    [Test]
    public async Task Should_Create_One_Launch_Record_For_Two_Requests_With_The_Same_Key()
    {
        var request = await LaunchRecordRequestAsync("create-launch-record-1");

        var first = await SendAsync(request);
        var second = await SendAsync(request);

        var created = await Assert.That(first.Value).IsTypeOf<CreateLaunchRecord.Response>();
        await second.Value.Should().BeEqualTo(created);
        await ( await CountAsync(context => context.LaunchRecords) ).Should().BeEqualTo(1);
    }

    [Test]
    public async Task Should_Answer_UnprocessableEntity_For_A_Launch_Record_Key_Sent_With_A_Different_Request()
    {
        var request = await LaunchRecordRequestAsync("create-launch-record-2");
        await SendAsync(request);

        var reused = await SendAsync(request with { Partner = "another partner" });

        await reused.Value.Should().BeOfType(typeof(UnprocessableEntity));
        await ( await CountAsync(context => context.LaunchRecords) ).Should().BeEqualTo(1);
    }

    private async Task<CreateLaunchRecord.Request> LaunchRecordRequestAsync(string key)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RocketDbContext>();
        var rocket = new ReadyRocket { Type = RocketType.Falcon9, SerialNumber = "12345678901234" };
        context.Add(rocket);
        await context.SaveChangesAsync(TestContext.CancellationToken);

        return new()
        {
            Partner = "partner",
            Payload = "geo-fence-ftl",
            RocketId = rocket.Id,
            ScheduledLaunchDate = Instant.FromUtc(2026, 12, 16, 12, 0).WithOffset(Offset.Zero),
            PayloadWeightKg = 100,
            IdempotencyKey = key,
        };
    }

    private async Task<int> CountAsync<T>(Func<RocketDbContext, DbSet<T>> set) where T : class
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        return await set(scope.ServiceProvider.GetRequiredService<RocketDbContext>()).CountAsync(TestContext.CancellationToken);
    }

    private async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(request, TestContext.CancellationToken);
    }
}
