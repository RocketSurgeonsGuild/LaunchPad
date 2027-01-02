using Keryx;

using Microsoft.EntityFrameworkCore;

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

public static partial class ChangeLaunch
{
    /// <summary>Change the plan of a launch</summary>
    /// <remarks>Only a launch that hasn't left can be changed. It keeps its booster and payload.</remarks>
    /// <param name="Id">The launch.</param>
    /// <param name="Mission">The name of the mission.</param>
    /// <param name="Pad">The pad it leaves from: 39A, 40 or 4E.</param>
    /// <param name="PlannedFor">When it is to leave, which is in the future.</param>
    /// <param name="IfMatch">The revision the launch was read at, from the <c>If-Match</c> header. The launch is changed only if it still has it.</param>
    [Validate]
    [RequireScope(Scopes.Plan)]
    public sealed record Request(
        LaunchId Id,
        [property: NotEmpty, MaxLength(100)] string Mission,
        [property: NotEmpty] string Pad,
        DateTimeOffset PlannedFor,
        [property: IfMatch] int? IfMatch = null
    ) : IRequest<Result>;

    public readonly union Result(LaunchModel, NotFound, Conflict, PreconditionFailed, UnprocessableEntity, Unauthorized, Forbidden);

    private static void Validate(IValidationBuilder<Request> v, TimeProvider time)
    {
        v.Ensure(x => x.Pad).Must(pad => Pads.All.Contains(pad)).WithMessage("The launch site has the pads 39A, 40 and 4E.");
        v.Ensure(x => x.PlannedFor).Must(plannedFor => plannedFor > time.GetUtcNow()).WithMessage("A launch is planned for the future.");
    }

    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, IEventPublisher events, CancellationToken cancellationToken)
    {
        if (await context.Launches.FindAsync([request.Id], cancellationToken) is not { } launch) return new NotFound($"Launch {request.Id} was not found");
        if (request.IfMatch is { } revision && revision != launch.Revision) return Changed(request.Id);
        if (launch.Status is not (LaunchStatus.Planned or LaunchStatus.Ready)) return new Conflict($"Launch {request.Id} is {launch.Status} and can't be changed any more");

        launch.Mission = request.Mission;
        launch.Pad = request.Pad;
        launch.PlannedFor = request.PlannedFor;
        launch.Revision++;
        await events.PublishAsync(new LaunchPlanned(launch.Id, launch.Mission, launch.Pad, launch.PlannedFor, launch.Revision), cancellationToken: cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // saved by someone else between the read and the save
            return Changed(request.Id);
        }

        return LaunchModel.From(launch);
    }

    private static PreconditionFailed Changed(LaunchId id) => new($"Launch {id} was changed since it was read");
}
