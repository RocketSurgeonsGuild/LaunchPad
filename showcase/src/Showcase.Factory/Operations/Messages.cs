using System.Runtime.Serialization;

using ProtoBuf;

using Showcase.Factory.Domain;

namespace Showcase.Factory.Operations;

/// <summary>An order, as the factory's callers see it.</summary>
// LaunchPad gives the requests and responses of an operation protobuf-net's compatibility level 300, with which an ID is a string and a time a
// google.protobuf.Timestamp. A message inside one, as this is, says so itself, or the .proto has protobuf-net's own bcl.proto types.
[DataContract]
[CompatibilityLevel(CompatibilityLevel.Level300)]
public sealed record Order(
    [property: DataMember(Order = 1)] Guid Id,
    [property: DataMember(Order = 2)] OrderKind Kind,
    [property: DataMember(Order = 3)] OrderStatus Status,
    [property: DataMember(Order = 4)] string SerialNumber,
    [property: DataMember(Order = 5)] DateTime OrderedAt,
    [property: DataMember(Order = 6)] DateTime? FinishesAt,
    [property: DataMember(Order = 7)] DateTime? CompletedAt
)
{
    internal static Order From(BuildOrder order) =>
        new(
            order.Id,
            order.Kind,
            order.Status,
            order.SerialNumber,
            // protobuf has a timestamp and no offset: the times travel as UTC
            order.OrderedAt.UtcDateTime,
            order.FinishesAt?.UtcDateTime,
            order.CompletedAt?.UtcDateTime
        );
}

/// <summary>The answer to a new order.</summary>
/// <param name="OrderId">The order, to look it up with.</param>
/// <param name="SerialNumber">What the finished item will be called.</param>
[DataContract]
public sealed record OrderReceipt([property: DataMember(Order = 1)] Guid OrderId, [property: DataMember(Order = 2)] string SerialNumber);
