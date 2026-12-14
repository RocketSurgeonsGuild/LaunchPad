using Rocket.Surgery.LaunchPad.Api;

using Sample.Core.Operations.Rockets;

namespace Sample.Minimal;

/// <summary>The rocket operations, mapped by the generator to /v1/rockets with app.MapRocketsEndpoints().</summary>
[OperationHost(RoutePrefix = "", Version = "1.0")]
[Operation<ListRockets.Request>]
[Operation<ListRocketPages.Request>(Route = "pages", Summary = "Search for rockets one page at a time")]
[Operation<GetRocket.Request>]
[Operation<CreateRocket.Request>]
[Operation<EditRocket.Request>]
[Operation<EditRocket.PatchRequest>]
[Operation<DeleteRocket.Request>]
internal static partial class RocketsEndpoints;
