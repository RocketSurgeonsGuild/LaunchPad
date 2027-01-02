using Keryx;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.Factory.Events;
using Showcase.Factory.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.Factory.Operations;

/// <summary>
///     One step of the factory's work: what is finished leaves for the launch site, and the next order of each kind starts, if the warehouse
///     has its parts. No API has it: <see cref="AssemblyLine" /> sends it, as the factory itself.
/// </summary>
public static partial class AdvanceAssemblyLine
{
    [RequireScope(Scopes.Assemble)]
    public sealed record Request : IRequest<Result>;

    /// <param name="Completed">How many orders left the factory.</param>
    /// <param name="Started">How many orders went on the line.</param>
    public sealed record Response(int Completed, int Started);

    public readonly union Result(Response, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(
        Request request,
        FactoryContext context,
        IEventPublisher events,
        IOptions<FactoryOptions> options,
        IFusionCache cache,
        TimeProvider time,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var settings = options.Value;
        var building = await context.Orders.Where(order => order.Status == OrderStatus.Building).ToListAsync(cancellationToken);

        var completed = 0;
        foreach (var order in building.Where(order => order.FinishesAt <= now))
        {
            order.Status = OrderStatus.Completed;
            order.CompletedAt = now;
            completed++;
            // Published before the save: the event is a row of the outbox, and is committed with the order or not at all.
            if (order.Kind == OrderKind.Booster)
            {
                await events.PublishAsync(
                    new BoosterCompleted(BoosterId.Create(order.Id), order.SerialNumber, order.Engines, now, now + settings.TransitTime),
                    cancellationToken: cancellationToken
                );
            }
            else
            {
                await events.PublishAsync(
                    new PayloadCompleted(
                        PayloadId.Create(order.Id),
                        order.PayloadName ?? order.SerialNumber,
                        order.PayloadKind ?? PayloadKind.Satellite,
                        order.PayloadMassKilograms ?? 0,
                        now,
                        now + settings.TransitTime
                    ),
                    cancellationToken: cancellationToken
                );
            }
        }

        var started = 0;
        // One booster and one payload at a time: the factory has one line and one clean room.
        foreach (var kind in Enum.GetValues<OrderKind>())
        {
            if (building.Any(order => order.Kind == kind && order.Status == OrderStatus.Building)) continue;
            var next = await context.Orders
                                    .Where(order => order.Kind == kind && order.Status == OrderStatus.Queued)
                                    .OrderBy(order => order.OrderedAt)
                                    .FirstOrDefaultAsync(cancellationToken);
            if (next is null) continue;
            if (kind == OrderKind.Booster && !await TakeParts(context, next.Engines, cancellationToken)) continue;

            next.Status = OrderStatus.Building;
            next.StartedAt = now;
            next.FinishesAt = now + ( kind == OrderKind.Booster ? settings.BoosterBuildTime : settings.PayloadBuildTime );
            started++;
        }

        if (completed + started > 0) await context.SaveChangesAsync(cancellationToken);
        // A booster that started took its parts: the cached count of the warehouse is old.
        if (started > 0) await cache.RemoveAsync(GetPartsInventory.CacheKey, token: cancellationToken);
        return new Response(completed, started);
    }

    // A booster is its engines, an oxygen tank and a methane tank. Without all of them the order waits, and those behind it too.
    private static async ValueTask<bool> TakeParts(FactoryContext context, int engines, CancellationToken cancellationToken)
    {
        var parts = await context.Parts.ToDictionaryAsync(part => part.Kind, cancellationToken);
        if (parts[PartKind.Engine].Quantity < engines || parts[PartKind.OxygenTank].Quantity < 1 || parts[PartKind.MethaneTank].Quantity < 1) return false;
        parts[PartKind.Engine].Quantity -= engines;
        parts[PartKind.OxygenTank].Quantity -= 1;
        parts[PartKind.MethaneTank].Quantity -= 1;
        return true;
    }
}
