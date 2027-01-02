using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Events;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Received;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.LaunchSite.Domain;

/// <summary>
///     Puts a payload on a booster for each planned launch the hangar has both for, the earliest launch first. Whatever changes the inventory
///     or the plans calls it after it has saved: an arrival, a booster that came back, a new or a cancelled launch.
/// </summary>
public sealed class PadCrew(LaunchSiteContext context, IEventPublisher events, IFusionCache cache, TimeProvider time)
{
    public async ValueTask<int> MountAsync(CancellationToken cancellationToken)
    {
        // The inventory has changed, or this wouldn't be called. The backplane tells the other instances to forget their copy too. A reader
        // that comes before the caller's transaction commits caches the old counts once more, for the ten seconds an entry lives.
        await cache.RemoveAsync(Operations.GetInventory.CacheKey, token: cancellationToken);

        var waiting = await context.Launches
                                   .Where(launch => launch.Status == LaunchStatus.Planned)
                                   .OrderBy(launch => launch.PlannedFor)
                                   .ToListAsync(cancellationToken);
        if (waiting.Count == 0) return 0;

        // A booster that has flown goes first: it is cheaper than a new one.
        var boosters = await context.Boosters
                                    .Where(booster => booster.Status == StockStatus.Available)
                                    .OrderByDescending(booster => booster.Flights)
                                    .ThenBy(booster => booster.ArrivedAt)
                                    .Take(waiting.Count)
                                    .ToListAsync(cancellationToken);
        var payloads = await context.Payloads
                                    .Where(payload => payload.Status == StockStatus.Available)
                                    .OrderBy(payload => payload.ArrivedAt)
                                    .Take(waiting.Count)
                                    .ToListAsync(cancellationToken);

        var mounted = Math.Min(waiting.Count, Math.Min(boosters.Count, payloads.Count));
        var now = time.GetUtcNow();
        for (var index = 0; index < mounted; index++)
        {
            var (launch, booster, payload) = ( waiting[index], boosters[index], payloads[index] );
            booster.Status = StockStatus.Mounted;
            payload.Status = StockStatus.Mounted;
            launch.BoosterId = booster.Id;
            launch.PayloadId = payload.Id;
            launch.Status = LaunchStatus.Ready;
            // Published before the save: the event is a row of the outbox, and is committed with the launch or not at all.
            await events.PublishAsync(
                new BoosterReady(launch.Id, booster.Id, booster.SerialNumber, payload.Id, payload.Name, now),
                cancellationToken: cancellationToken
            );
        }

        if (mounted > 0) await context.SaveChangesAsync(cancellationToken);
        return mounted;
    }
}
