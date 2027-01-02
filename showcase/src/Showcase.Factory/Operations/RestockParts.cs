using System.Runtime.Serialization;

using Keryx;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.Factory.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.Factory.Operations;

public static partial class RestockParts
{
    /// <summary>Deliver parts to the warehouse</summary>
    /// <remarks>A tank of each kind comes with every three engines. What the warehouse has no room for goes back.</remarks>
    /// <param name="Engines">How many engines the delivery brings.</param>
    [DataContract]
    [Validate]
    [RequireScope(Scopes.Supply)]
    public sealed record Request([property: DataMember(Order = 1), InclusiveBetween(1, 100)] int Engines) : IRequest<Result>;

    public readonly union Result(GetPartsInventory.Response, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, FactoryContext context, IOptions<FactoryOptions> options, IFusionCache cache, CancellationToken cancellationToken)
    {
        var parts = await context.Parts.ToDictionaryAsync(part => part.Kind, cancellationToken);
        var capacity = options.Value.WarehouseCapacity;
        var tanks = Math.Max(1, request.Engines / 3);
        parts[PartKind.Engine].Quantity = Math.Min(capacity, parts[PartKind.Engine].Quantity + request.Engines);
        parts[PartKind.OxygenTank].Quantity = Math.Min(capacity / 3, parts[PartKind.OxygenTank].Quantity + tanks);
        parts[PartKind.MethaneTank].Quantity = Math.Min(capacity / 3, parts[PartKind.MethaneTank].Quantity + tanks);
        await context.SaveChangesAsync(cancellationToken);
        // Saved, so the cached count is old. The backplane tells the other instances.
        await cache.RemoveAsync(GetPartsInventory.CacheKey, token: cancellationToken);
        return new GetPartsInventory.Response(parts[PartKind.Engine].Quantity, parts[PartKind.OxygenTank].Quantity, parts[PartKind.MethaneTank].Quantity);
    }
}
