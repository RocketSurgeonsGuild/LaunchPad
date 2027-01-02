using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;
using Showcase.LaunchSite.Domain;

namespace Showcase.LaunchSite.Operations;

public static partial class GetLaunch
{
    /// <summary>A launch</summary>
    /// <param name="Id">The launch.</param>
    [RequireScope(Scopes.Read)]
    public sealed record Request(LaunchId Id) : IRequest<Result>;

    public readonly union Result(LaunchModel, NotFound, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, CancellationToken cancellationToken) =>
        await context.Launches.FindAsync([request.Id], cancellationToken) is { } launch
            ? LaunchModel.From(launch)
            : new NotFound($"Launch {request.Id} was not found");
}
