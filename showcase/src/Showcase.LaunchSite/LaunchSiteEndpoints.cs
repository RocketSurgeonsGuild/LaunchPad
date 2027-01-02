using Rocket.Surgery.LaunchPad.Api;

using Showcase.LaunchSite.Operations;

namespace Showcase.LaunchSite;

/// <summary>The inventory of the launch site, mapped to /api/v1/inventory with app.MapInventoryEndpoints().</summary>
[OperationHost(Version = "1")]
[Operation<GetInventory.Request>(Route = "")]
[Operation<ListBoosters.Request>(Route = "boosters")]
[Operation<ListPayloads.Request>(Route = "payloads")]
internal static partial class InventoryEndpoints;

/// <summary>The launches, mapped to /api/v1/launches with app.MapLaunchesEndpoints().</summary>
[OperationHost(Version = "1")]
[Operation<ListLaunches.Request>]
[Operation<GetLaunch.Request>]
[Operation<PlanLaunch.Request>(Route = "", Verb = "POST")]
[Operation<ChangeLaunch.Request>]
[Operation<CancelLaunch.Request>(Route = "{id}/cancel", Verb = "POST")]
internal static partial class LaunchesEndpoints;
