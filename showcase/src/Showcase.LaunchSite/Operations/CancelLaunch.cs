using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class CancelLaunch
{
    /// <summary>Cancel a launch</summary>
    /// <remarks>Its booster and payload go back to the hangar, where the next planned launch gets them.</remarks>
    /// <param name="Id">The launch.</param>
    /// <param name="Reason">Why it is cancelled.</param>
    [Validate]
    [RequireScope(Scopes.Plan)]
    public sealed record Request(LaunchId Id, [property: NotEmpty, MaxLength(200)] string Reason) : IRequest<Result>;

    public readonly union Result(LaunchModel, NotFound, Conflict, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(
        Request request,
        LaunchSiteContext context,
        IEventPublisher events,
        PadCrew crew,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        if (await context.Launches.FindAsync([request.Id], cancellationToken) is not { } launch) return new NotFound($"Launch {request.Id} was not found");
        // Cancelled twice is cancelled: the second caller gets the same launch.
        if (launch.Status == LaunchStatus.Cancelled) return LaunchModel.From(launch);
        if (launch.Status is not (LaunchStatus.Planned or LaunchStatus.Ready)) return new Conflict($"Launch {request.Id} is {launch.Status} and can't be cancelled any more");

        if (launch.BoosterId is { } boosterId && await context.Boosters.FindAsync([boosterId], cancellationToken) is { } booster) booster.Status = StockStatus.Available;
        if (launch.PayloadId is { } payloadId && await context.Payloads.FindAsync([payloadId], cancellationToken) is { } payload) payload.Status = StockStatus.Available;
        launch.BoosterId = null;
        launch.PayloadId = null;
        launch.Status = LaunchStatus.Cancelled;
        launch.CancelReason = request.Reason;
        launch.Revision++;
        await events.PublishAsync(new LaunchCancelled(launch.Id, request.Reason, time.GetUtcNow()), cancellationToken: cancellationToken);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new Conflict($"Launch {request.Id} was changed while it was cancelled");
        }

        await crew.MountAsync(cancellationToken);
        return LaunchModel.From(launch);
    }
}
