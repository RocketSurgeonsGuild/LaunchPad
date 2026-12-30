using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Api;

using Sample.Events;

namespace Sample.Tracking;

public static partial class ListTracks
{
    /// <summary>The rockets the ground stations follow, the last twenty</summary>
    /// <remarks>A page reads them after it has connected, as it gets only the events published from then on.</remarks>
    public sealed record Request : IRequest<IReadOnlyList<RocketTracked>>;

    private static async ValueTask<IReadOnlyList<RocketTracked>> Handle(Request request, TrackingContext context, CancellationToken cancellationToken) =>
        await context.Tracks
                     .OrderByDescending(track => track.TrackedAt)
                     .Take(20)
                     .Select(track => new RocketTracked(track.LaunchId, track.Rocket, track.Station, track.TrackedAt))
                     .ToListAsync(cancellationToken);
}

[Operation<ListTracks.Request>]
internal static partial class TracksEndpoints;
