using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.LaunchSite.Operations;

public static partial class GetInventory
{
    /// <summary>What the hangar has</summary>
    /// <remarks>Only what is free for a launch counts: a booster on a pad or in flight is not in the inventory.</remarks>
    [RequireScope(Scopes.Read)]
    public sealed record Request : IRequest<Result>;

    /// <summary>The inventory</summary>
    /// <param name="Boosters">Boosters free for a launch.</param>
    /// <param name="Payloads">Payloads free for a launch.</param>
    /// <param name="LaunchesWaiting">Planned launches that have no booster and payload yet.</param>
    public sealed record Response(int Boosters, int Payloads, int LaunchesWaiting);

    public readonly union Result(Response, Unauthorized, Forbidden);

    /// <summary>The key of the cached answer. Whatever changes the inventory removes it: <see cref="PadCrew" /> does, which all of that calls.</summary>
    internal const string CacheKey = "launch-site:inventory";

    // Every page of the dashboard asks for this. The counts are read once for all of them, and again when something changed or after ten
    // seconds, whichever comes first.
    private static async ValueTask<Result> Handle(Request request, LaunchSiteContext context, IFusionCache cache, CancellationToken cancellationToken) =>
        await cache.GetOrSetAsync<Response>(
            CacheKey,
            async (_, token) => new Response(
                await context.Boosters.CountAsync(booster => booster.Status == StockStatus.Available, token),
                await context.Payloads.CountAsync(payload => payload.Status == StockStatus.Available, token),
                await context.Launches.CountAsync(launch => launch.Status == LaunchStatus.Planned, token)
            ),
            token: cancellationToken
        );
}
