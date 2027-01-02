using System.Runtime.Serialization;

using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.Factory.Domain;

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

    private static async ValueTask<Result> Handle(Request request, FactoryContext context, CancellationToken cancellationToken)
    {
        var parts = await context.Parts.AsNoTracking().ToDictionaryAsync(part => part.Kind, part => part.Quantity, cancellationToken);
        return new Response(
            parts.GetValueOrDefault(PartKind.Engine),
            parts.GetValueOrDefault(PartKind.OxygenTank),
            parts.GetValueOrDefault(PartKind.MethaneTank)
        );
    }
}
