using Keryx;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Sample.Core.Domain;
using Sample.Core.Models;
using Sample.Core.Operations.LaunchRecords;
using Sample.Core.Operations.Rockets;
using Serilog.Events;

namespace Sample.Core.Tests;

// The samples' strong IDs accept the empty Guid (RejectEmpty = false), and a struct domain primitive has a default instance with no value at all:
// the IsAssigned rule of every operation that takes an ID rejects both, before the handler looks the ID up: the operation answers the
// UnprocessableEntity case of its result, and a stream throws ValidationFailedException.
public class UnassignedIdTests() : HandleTestHostBase(LogEventLevel.Verbose)
{
    [Test]
    [MethodDataSource(nameof(UnassignedIds))]
    public async Task Should_Reject_An_Unassigned_Id(UnassignedIdCase testCase)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var answer = await testCase.Send(scope.ServiceProvider.GetRequiredService<IMediator>(), TestContext.CancellationToken);

        var problem = await Assert.That(answer).IsTypeOf<UnprocessableEntity>();
        await problem!.Errors.Keys.Should().Contain(testCase.PropertyName);
    }

    // A stream has no response to answer with: it throws when its first item is asked for, and the handler never runs.
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Should_Reject_A_Stream_With_An_Unassigned_Id(bool emptyGuid)
    {
        await using var scope = ServiceProvider.CreateAsyncScope();
        var request = new GetRocketLaunchRecords.Request { Id = emptyGuid ? RocketId.Create(Guid.Empty) : RocketId.Empty };
        var stream = scope.ServiceProvider.GetRequiredService<IMediator>().Stream(request, TestContext.CancellationToken);

        var exception = await Assert.That(async () => await stream.ToListAsync(TestContext.CancellationToken)).Throws<ValidationFailedException>();
        await exception!.Result.Failures.Select(z => z.Path).Should().BeEquivalentTo([nameof(GetRocketLaunchRecords.Request.Id),]);
    }

    public static IEnumerable<Func<UnassignedIdCase>> UnassignedIds()
    {
        // RocketId.Empty is the default instance of the struct (IsDefault); Create(Guid.Empty) holds the empty Guid.
        (string Kind, RocketId Rocket, LaunchRecordId LaunchRecord)[] kinds =
        [
            ("default", RocketId.Empty, LaunchRecordId.Empty),
            ("Guid.Empty", RocketId.Create(Guid.Empty), LaunchRecordId.Create(Guid.Empty)),
        ];

        foreach (var (kind, rocket, launchRecord) in kinds)
        {
            yield return () => new($"GetRocket ({kind})", nameof(GetRocket.Request.Id), async (m, ct) => ( await m.Send(new GetRocket.Request(rocket), ct) ).Value);
            yield return () => new($"DeleteRocket ({kind})", nameof(DeleteRocket.Request.Id), async (m, ct) => ( await m.Send(new DeleteRocket.Request(rocket), ct) ).Value);
            yield return () => new(
                $"EditRocket ({kind})",
                nameof(EditRocket.Request.Id),
                async (m, ct) => ( await m.Send(new EditRocket.Request { Id = rocket, SerialNumber = "12345678901234", Type = RocketType.Falcon9 }, ct) ).Value
            );
            yield return () => new(
                $"GetRocketLaunchRecord rocket ({kind})",
                nameof(GetRocketLaunchRecord.Request.Id),
                async (m, ct) => ( await m.Send(new GetRocketLaunchRecord.Request { Id = rocket, LaunchRecordId = LaunchRecordId.Create() }, ct) ).Value
            );
            yield return () => new(
                $"GetRocketLaunchRecord launch record ({kind})",
                nameof(GetRocketLaunchRecord.Request.LaunchRecordId),
                async (m, ct) => ( await m.Send(new GetRocketLaunchRecord.Request { Id = RocketId.Create(), LaunchRecordId = launchRecord }, ct) ).Value
            );
            yield return () => new(
                $"GetLaunchRecord ({kind})",
                nameof(GetLaunchRecord.Request.Id),
                async (m, ct) => ( await m.Send(new GetLaunchRecord.Request(launchRecord), ct) ).Value
            );
            yield return () => new(
                $"DeleteLaunchRecord ({kind})",
                nameof(DeleteLaunchRecord.Request.Id),
                async (m, ct) => ( await m.Send(new DeleteLaunchRecord.Request(launchRecord), ct) ).Value
            );
            yield return () => new(
                $"CreateLaunchRecord ({kind})",
                nameof(CreateLaunchRecord.Request.RocketId),
                async (m, ct) => ( await m.Send(
                    new CreateLaunchRecord.Request
                    {
                        RocketId = rocket,
                        Partner = "partner",
                        Payload = "payload",
                        ScheduledLaunchDate = ScheduledLaunchDate,
                    },
                    ct
                ) ).Value
            );
            yield return () => new(
                $"EditLaunchRecord launch record ({kind})",
                nameof(EditLaunchRecord.Request.Id),
                async (m, ct) => ( await m.Send(EditLaunchRecordRequest(launchRecord, RocketId.Create()), ct) ).Value
            );
            yield return () => new(
                $"EditLaunchRecord rocket ({kind})",
                nameof(EditLaunchRecord.Request.RocketId),
                async (m, ct) => ( await m.Send(EditLaunchRecordRequest(LaunchRecordId.Create(), rocket), ct) ).Value
            );
        }
    }

    private static EditLaunchRecord.Request EditLaunchRecordRequest(LaunchRecordId id, RocketId rocketId) => new()
    {
        Id = id,
        RocketId = rocketId,
        Partner = "partner",
        Payload = "payload",
        ScheduledLaunchDate = ScheduledLaunchDate,
    };

    private static readonly OffsetDateTime ScheduledLaunchDate = OffsetDateTime.FromDateTimeOffset(new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero));

    /// <summary>A request whose ID is not assigned, sent through the mediator: <c>Send</c> answers the case of its result.</summary>
    public sealed class UnassignedIdCase
    {
        internal UnassignedIdCase(string name, string propertyName, Func<IMediator, CancellationToken, Task<object?>> send)
        {
            Name = name;
            PropertyName = propertyName;
            Send = send;
        }

        public string Name { get; }
        public string PropertyName { get; }
        internal Func<IMediator, CancellationToken, Task<object?>> Send { get; }

        public override string ToString() => Name;
    }
}
