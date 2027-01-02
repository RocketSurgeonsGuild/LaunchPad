using System.Text.Json.Serialization;

using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite.Operations;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;

namespace Showcase.LaunchSite;

/// <summary>
///     The requests and responses declared in this project: LaunchPad serializes nothing through reflection. The events come from a library,
///     so the build writes a context for them.
/// </summary>
[JsonSerializable(typeof(GetInventory.Response), TypeInfoPropertyName = "GetInventoryResponse")]
[JsonSerializable(typeof(OffsetPage<BoosterModel>))]
[JsonSerializable(typeof(OffsetPage<PayloadModel>))]
[JsonSerializable(typeof(OffsetPage<LaunchModel>))]
[JsonSerializable(typeof(LaunchModel))]
[JsonSerializable(typeof(PlanLaunch.Request), TypeInfoPropertyName = "PlanLaunchRequest")]
[JsonSerializable(typeof(PlanLaunch.Response), TypeInfoPropertyName = "PlanLaunchResponse")]
[JsonSerializable(typeof(ChangeLaunch.Request), TypeInfoPropertyName = "ChangeLaunchRequest")]
[JsonSerializable(typeof(CancelLaunch.Request), TypeInfoPropertyName = "CancelLaunchRequest")]
// What FusionCache keeps in Valkey: the value in its envelope.
[JsonSerializable(typeof(FusionCacheDistributedEntry<GetInventory.Response>))]
internal sealed partial class LaunchSiteJsonContext : JsonSerializerContext;
