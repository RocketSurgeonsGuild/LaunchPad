using Rocket.Surgery.LaunchPad.Api;

using Showcase.Factory.Operations;

namespace Showcase.Factory;

/// <summary>The factory's gRPC service, <c>factory.Factory</c>. LaunchPad writes it from this list.</summary>
[OperationHost(Group = "factory")]
[Operation<GetPartsInventory.Request>]
[Operation<ListOrders.Request>]
[Operation<OrderBooster.Request>]
[Operation<OrderPayload.Request>]
[Operation<RestockParts.Request>]
public partial class FactoryService;
