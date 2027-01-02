using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class PlanLaunch
{
    /// <summary>Plan a launch</summary>
    /// <remarks>
    ///     The launch gets a booster and a payload as soon as the hangar has both, the earliest launch first. The control room launches it at
    ///     its time, if it is ready by then.
    /// </remarks>
    /// <param name="Mission">The name of the mission.</param>
    /// <param name="Pad">The pad it leaves from: 39A, 40 or 4E.</param>
    /// <param name="PlannedFor">When it is to leave, which is in the future.</param>
    /// <param name="IdempotencyKey">
    ///     A key the caller chooses for this launch, from the <c>Idempotency-Key</c> header: the request sent again with it is answered with the
    ///     first answer and plans nothing, so a caller that lost the answer can retry safely.
    /// </param>
    [Validate]
    [RequireScope(Scopes.Plan)]
    public sealed record Request(
        [property: NotEmpty, MaxLength(100)] string Mission,
        [property: NotEmpty] string Pad,
        DateTimeOffset PlannedFor,
        [property: IdempotencyKey] string? IdempotencyKey = null
    ) : IRequest<Result>;

    /// <summary>The launch that was planned</summary>
    /// <param name="Id">The launch.</param>
    [Creates(typeof(GetLaunch.Request))]
    public sealed record Response(LaunchId Id);

    public readonly union Result(Response, Conflict, UnprocessableEntity, Unauthorized, Forbidden);

    // The rules an attribute can't state: they need the pads, and the time.
    private static void Validate(IValidationBuilder<Request> v, TimeProvider time)
    {
        v.Ensure(x => x.Pad).Must(pad => Pads.All.Contains(pad)).WithMessage("The launch site has the pads 39A, 40 and 4E.");
        v.Ensure(x => x.PlannedFor).Must(plannedFor => plannedFor > time.GetUtcNow()).WithMessage("A launch is planned for the future.");
    }

    private static async ValueTask<Result> Handle(
        Request request,
        LaunchSiteContext context,
        IEventPublisher events,
        PadCrew crew,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var launch = new Launch
        {
            Id = LaunchId.Create(Guid.CreateVersion7()),
            Mission = request.Mission,
            Pad = request.Pad,
            PlannedFor = request.PlannedFor,
            Status = LaunchStatus.Planned,
            Revision = 1,
            CreatedAt = time.GetUtcNow(),
        };
        context.Launches.Add(launch);
        // Published before the save: the event is a row of the outbox, and is committed with the launch or not at all.
        await events.PublishAsync(new LaunchPlanned(launch.Id, launch.Mission, launch.Pad, launch.PlannedFor, launch.Revision), cancellationToken: cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await crew.MountAsync(cancellationToken);
        return new Response(launch.Id);
    }
}

/// <summary>The pads of the launch site.</summary>
public static class Pads
{
    public static IReadOnlyList<string> All { get; } = ["39A", "40", "4E"];
}
