using System.Text.Json.Serialization;

using Sample.Events;

namespace Sample.Tracking;

/// <summary>
///     The responses declared in this project. The events come from a library, so the build writes a context for them.
/// </summary>
[JsonSerializable(typeof(IReadOnlyList<RocketTracked>))]
internal sealed partial class TrackingJsonContext : JsonSerializerContext;
