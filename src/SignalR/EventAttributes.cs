using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rocket.Surgery.LaunchPad.AspNetCore.SignalR;

/// <summary>
///     The second argument of the client's method: what CloudEvents calls the attributes of an event, by their CloudEvents names, whatever the
///     application's JSON options are.
/// </summary>
/// <param name="Id">The ID of the publish, the same on every event host.</param>
/// <param name="Type">The event's name on the wire.</param>
/// <param name="Time">When the event was published.</param>
/// <param name="TraceParent">The trace the event was published in; left out when there was none.</param>
internal sealed record EventAttributes(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("time")] DateTimeOffset Time,
    [property: JsonPropertyName("traceparent"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TraceParent
);

/// <summary>What the arguments of a client's method are written with: SignalR asks for the metadata of <see cref="object" /> before that of the argument itself.</summary>
[JsonSerializable(typeof(EventAttributes))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(object))]
internal sealed partial class EventsJsonContext : JsonSerializerContext;
