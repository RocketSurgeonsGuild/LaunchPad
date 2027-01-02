using System.Text.Json.Serialization;

using Rocket.Surgery.LaunchPad.Foundation;

using Showcase.LaunchSite.Events;
using Showcase.LaunchSite.Operations;
using Showcase.LaunchSite.Received;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;

namespace Showcase.LaunchSite;

/// <summary>
///     The JSON of the launch site: its requests and responses, the events it sends and the ones it receives. LaunchPad serializes nothing
///     through reflection, so each is declared here.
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
// The events the launch site sends
[JsonSerializable(typeof(LaunchPlanned))]
[JsonSerializable(typeof(LaunchCancelled))]
[JsonSerializable(typeof(BoosterReady))]
// The events it receives: the records its build writes from the documents of the factory and the control room
[JsonSerializable(typeof(BoosterCompleted))]
[JsonSerializable(typeof(PayloadCompleted))]
[JsonSerializable(typeof(RocketLaunched))]
[JsonSerializable(typeof(RocketLost))]
[JsonSerializable(typeof(BoosterReturned))]
[JsonSerializable(typeof(BoosterLost))]
[JsonSerializable(typeof(PayloadDeployed))]
internal sealed partial class LaunchSiteJsonContext : JsonSerializerContext;
