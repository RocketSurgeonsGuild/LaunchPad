using System.Runtime.Serialization;

using Keryx;

using Microsoft.EntityFrameworkCore;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.Factory.Domain;

namespace Showcase.Factory.Operations;

public static partial class ListOrders
{
    /// <summary>The orders, the newest first</summary>
    /// <param name="OpenOnly">Leave out the orders that have left the factory.</param>
    [DataContract]
    [RequireScope(Scopes.Read)]
    public sealed record Request([property: DataMember(Order = 1)] bool OpenOnly) : IRequest<Result>;

    [DataContract]
    public sealed record Response([property: DataMember(Order = 1)] IReadOnlyList<Order> Orders);

    public readonly union Result(Response, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, FactoryContext context, CancellationToken cancellationToken)
    {
        var orders = await context.Orders.AsNoTracking()
                                  .Where(order => !request.OpenOnly || order.Status != OrderStatus.Completed)
                                  .OrderByDescending(order => order.OrderedAt)
                                  .Take(50)
                                  .ToListAsync(cancellationToken);
        return new Response([.. orders.Select(Order.From)]);
    }
}
