using System.Runtime.Serialization;

using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.Factory.Domain;

using ZiggyCreatures.Caching.Fusion;

namespace Showcase.Factory.Operations;

public static partial class GetPartsInventory
{
    /// <summary>The parts in the warehouse</summary>
    [DataContract]
    [RequireScope(Scopes.Read)]
    public sealed record Request : IRequest<Result>;

    /// <summary>How many of each part there are.</summary>
    [DataContract]
    public sealed record Response(
        [property: DataMember(Order = 1)] int Engines,
        [property: DataMember(Order = 2)] int OxygenTanks,
        [property: DataMember(Order = 3)] int MethaneTanks
    );

    public readonly union Result(Response, Unauthorized, Forbidden);

    /// <summary>The key of the cached answer. What takes parts or brings them removes it.</summary>
    internal const string CacheKey = "factory:parts";

    // The warehouse is counted once for everyone who asks, and again when parts came or went, or after ten seconds.
    private static async ValueTask<Result> Handle(Request request, FactoryContext context, IFusionCache cache, CancellationToken cancellationToken) =>
        await cache.GetOrSetAsync<Response>(
            CacheKey,
            async (_, token) =>
            {
                var parts = await context.Parts.AsNoTracking().ToDictionaryAsync(part => part.Kind, part => part.Quantity, token);
                return new Response(parts.GetValueOrDefault(PartKind.Engine), parts.GetValueOrDefault(PartKind.OxygenTank), parts.GetValueOrDefault(PartKind.MethaneTank));
            },
            token: cancellationToken
        );
}
