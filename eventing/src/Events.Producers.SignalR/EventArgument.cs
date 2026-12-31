using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     An argument of a client's method that is JSON already. SignalR's JSON protocol writes it as it is, and <see cref="EventMessagePackProtocol" />
///     as the same data in MessagePack. A type of its own, so nothing changes for a <see cref="JsonElement" /> the application sends from its hubs.
/// </summary>
/// <param name="Json">The argument.</param>
[JsonConverter(typeof(Converter))]
internal sealed record EventArgument(JsonElement Json)
{
    internal sealed class Converter : JsonConverter<EventArgument>
    {
        public override EventArgument Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(JsonElement.ParseValue(ref reader));

        public override void Write(Utf8JsonWriter writer, EventArgument value, JsonSerializerOptions options) => value.Json.WriteTo(writer);
    }
}
