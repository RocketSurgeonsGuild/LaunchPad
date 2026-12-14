using Rocket.Surgery.LaunchPad.Api;

using Sample.Core.Operations.Rockets;

namespace Sample.Minimal;

/// <summary>The rocket operations, mapped by the generator to /v1/rockets with app.MapRocketsEndpoints().</summary>
/// <remarks>Private: the operations of the application's own front end (Sample.BlazorWasm), described by the private-v1 document.</remarks>
[OperationHost(RoutePrefix = "", Version = "1.0")]
[Operation<ListRockets.Request>(Audience = ApiAudience.Private)]
[Operation<ListRocketPages.Request>(Route = "pages", Summary = "Search for rockets one page at a time", Audience = ApiAudience.Private)]
[Operation<GetRocket.Request>(Audience = ApiAudience.Private)]
[Operation<CreateRocket.Request>(Audience = ApiAudience.Private)]
[Operation<EditRocket.Request>(Audience = ApiAudience.Private)]
[Operation<EditRocket.PatchRequest>(Audience = ApiAudience.Private)]
[Operation<DeleteRocket.Request>(Audience = ApiAudience.Private)]
internal static partial class RocketsEndpoints;
