using System.Runtime.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.Factory.Domain;

namespace Showcase.Factory.Operations;

public static partial class OrderBooster
{
    /// <summary>Order a booster</summary>
    /// <remarks>The assembly line builds it when its turn comes and the warehouse has the parts: its engines, an oxygen tank and a methane tank.</remarks>
    /// <param name="Engines">How many engines it has: 1, 3 or 9.</param>
    [DataContract]
    [Validate]
    [RequireScope(Scopes.Order)]
    public sealed record Request([property: DataMember(Order = 1), InclusiveBetween(1, 9)] int Engines) : IRequest<Result>;

    public readonly union Result(OrderReceipt, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, FactoryContext context, TimeProvider time, CancellationToken cancellationToken)
    {
        var id = Guid.CreateVersion7();
        var order = new BuildOrder
        {
            Id = id,
            Kind = OrderKind.Booster,
            Status = OrderStatus.Queued,
            SerialNumber = $"B{id.ToString("N")[^6..].ToUpperInvariant()}",
            Engines = request.Engines,
            OrderedAt = time.GetUtcNow(),
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);
        return new OrderReceipt(order.Id, order.SerialNumber);
    }
}
