using System.Runtime.Serialization;

using Keryx;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

using Showcase.Factory.Events;
using Showcase.Factory.Domain;

namespace Showcase.Factory.Operations;

public static partial class OrderPayload
{
    /// <summary>Order a payload</summary>
    /// <param name="Name">What it is called.</param>
    /// <param name="Kind">What it is.</param>
    /// <param name="MassKilograms">Its mass. A booster lifts 20 tonnes at most.</param>
    [DataContract]
    [Validate]
    [RequireScope(Scopes.Order)]
    public sealed record Request(
        [property: DataMember(Order = 1), NotEmpty, MaxLength(100)] string Name,
        [property: DataMember(Order = 2), IsInEnum] PayloadKind Kind,
        [property: DataMember(Order = 3), InclusiveBetween(1, 20_000)] int MassKilograms
    ) : IRequest<Result>;

    public readonly union Result(OrderReceipt, UnprocessableEntity, Unauthorized, Forbidden);

    private static async ValueTask<Result> Handle(Request request, FactoryContext context, TimeProvider time, CancellationToken cancellationToken)
    {
        var order = new BuildOrder
        {
            Id = Guid.CreateVersion7(),
            Kind = OrderKind.Payload,
            Status = OrderStatus.Queued,
            SerialNumber = request.Name,
            PayloadName = request.Name,
            PayloadKind = request.Kind,
            PayloadMassKilograms = request.MassKilograms,
            OrderedAt = time.GetUtcNow(),
        };
        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);
        return new OrderReceipt(order.Id, order.SerialNumber);
    }
}
