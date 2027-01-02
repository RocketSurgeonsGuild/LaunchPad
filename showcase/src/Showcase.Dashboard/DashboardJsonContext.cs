using System.Text.Json;
using System.Text.Json.Serialization;

using Showcase.Dashboard.Identity;
using Showcase.Dashboard.Telemetry;

using ZiggyCreatures.Caching.Fusion.Internals.Distributed;

namespace Showcase.Dashboard;

/// <summary>
///     The JSON the dashboard reads and writes itself: the events the control room pushes, and the session tokens it keeps in the cache.
///     LaunchPad never serializes JSON through reflection, so every type is named here.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(RocketPosition))]
[JsonSerializable(typeof(FlightChanged))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(StoredTokens))]
[JsonSerializable(typeof(FusionCacheDistributedEntry<string>))]
internal sealed partial class DashboardJsonContext : JsonSerializerContext;
