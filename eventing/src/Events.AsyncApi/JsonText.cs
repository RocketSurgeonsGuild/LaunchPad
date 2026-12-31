using System.Text.Json;

using ByteBard.AsyncAPI.Models;
using ByteBard.AsyncAPI.Models.Interfaces;
using ByteBard.AsyncAPI.Writers;

namespace Rocket.Surgery.LaunchPad.Events.AsyncApi;

/// <summary>
///     Writes JSON text into a document as it is, in the document's own format. The object model's <c>AsyncApiAny</c> reads text that looks like
///     a date as one and writes it in the time zone of the machine, which would move a deprecation date by a day.
/// </summary>
internal static class JsonText
{
    /// <summary>
    ///     The members of a JSON object as bindings: the <c>x-</c> fields a transport puts under <c>bindings</c>. Not as extension fields, since
    ///     the object model leaves out <c>bindings</c> that hold nothing else.
    /// </summary>
    public static AsyncApiBindings<TBinding> Bindings<TBinding>([StringSyntax(StringSyntaxAttribute.Json)] string? json)
        where TBinding : IBinding
    {
        var bindings = new AsyncApiBindings<TBinding>();
        if (json is null) return bindings;
        using var document = JsonDocument.Parse(json);
        foreach (var member in document.RootElement.EnumerateObject()) bindings[member.Name] = (TBinding)(IBinding)new Binding(member.Name, member.Value.Clone());
        return bindings;
    }

    /// <summary>A text as an extension field.</summary>
    public static IAsyncApiExtension Text(string value) => new TextExtension(value);

    /// <summary>A list of texts as an extension field.</summary>
    public static IAsyncApiExtension Texts(IReadOnlyList<string> values) => new TextsExtension(values);

    /// <summary>A JSON schema as the schema of a message's headers.</summary>
    public static AsyncApiMultiFormatSchema Schema([StringSyntax(StringSyntaxAttribute.Json)] string json)
    {
        using var document = JsonDocument.Parse(json);
        return new RawSchema(document.RootElement.Clone());
    }

    private static void Write(IAsyncApiWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var member in value.EnumerateObject())
                {
                    writer.WritePropertyName(member.Name);
                    Write(writer, member.Value);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray()) Write(writer, item);
                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteValue(value.GetString()!);
                break;
            case JsonValueKind.Number when value.TryGetInt32(out var number):
                writer.WriteValue(number);
                break;
            case JsonValueKind.Number:
                writer.WriteValue(value.GetDecimal());
                break;
            case JsonValueKind.True or JsonValueKind.False:
                writer.WriteValue(value.GetBoolean());
                break;
            case JsonValueKind.Null or JsonValueKind.Undefined:
            default:
                writer.WriteNull();
                break;
        }
    }

    private sealed class Binding(string key, JsonElement value) : IChannelBinding, IOperationBinding, IMessageBinding
    {
        public string BindingKey => key;

        public string BindingVersion { get; set; } = "";

        public IDictionary<string, IAsyncApiExtension> Extensions { get; set; } = new Dictionary<string, IAsyncApiExtension>();

        public void SerializeV2(IAsyncApiWriter writer) => Write(writer, value);

        public void SerializeV3(IAsyncApiWriter writer) => Write(writer, value);
    }

    private sealed class TextExtension(string value) : IAsyncApiExtension
    {
        public void Write(IAsyncApiWriter writer) => writer.WriteValue(value);
    }

    private sealed class TextsExtension(IReadOnlyList<string> values) : IAsyncApiExtension
    {
        public void Write(IAsyncApiWriter writer)
        {
            writer.WriteStartArray();
            foreach (var value in values) writer.WriteValue(value);
            writer.WriteEndArray();
        }
    }

    private sealed class RawSchema(JsonElement value) : AsyncApiMultiFormatSchema
    {
        public override void SerializeV2(IAsyncApiWriter writer) => Write(writer, value);

        public override void SerializeV3(IAsyncApiWriter writer) => Write(writer, value);
    }
}
