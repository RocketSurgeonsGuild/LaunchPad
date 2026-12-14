using System.Buffers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     A stored response: the name of its case and the case's value, written and read through the metadata of the application's JSON
///     options, never by reflection. The <see cref="IIdempotentRequest{TRequest,TResponse}" />s LaunchPad's analyzer writes use it.
/// </summary>
[PublicAPI]
public readonly struct IdempotentResponse
{
    private readonly JsonElement _value;

    private IdempotentResponse(string? @case, JsonElement value)
    {
        Case = @case;
        _value = value;
    }

    /// <summary>The name of the case the stored response is, or null when the entry is not a stored response.</summary>
    public string? Case { get; }

    /// <summary>Writes a response of a case.</summary>
    /// <param name="case">The name of the case.</param>
    /// <param name="value">The case's value.</param>
    /// <param name="options">The application's JSON options, whose metadata writes the value.</param>
    /// <typeparam name="T">The case's type.</typeparam>
    /// <returns>The entry.</returns>
    public static byte[] Write<T>(string @case, T value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("case", @case);
            writer.WritePropertyName("value");
            JsonSerializer.Serialize(writer, value, TypeInfo<T>(options));
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>Writes a response of a case that has no value: the mediator's unit, or a null response.</summary>
    /// <param name="case">The name of the case.</param>
    /// <returns>The entry.</returns>
    public static byte[] Write(string @case)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("case", @case);
            writer.WriteNull("value");
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }

    /// <summary>Opens a stored entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The response; its <see cref="Case" /> is null when the entry is not one.</returns>
    public static IdempotentResponse Open(ReadOnlyMemory<byte> entry)
    {
        try
        {
            using var document = JsonDocument.Parse(entry);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
             && root.TryGetProperty("case", out var name)
             && name.ValueKind == JsonValueKind.String
             && root.TryGetProperty("value", out var value)
                    ? new(name.GetString(), value.Clone())
                    : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>Reads the case's value.</summary>
    /// <param name="options">The application's JSON options, whose metadata reads the value.</param>
    /// <typeparam name="T">The case's type.</typeparam>
    /// <returns>The value.</returns>
    public T Read<T>(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return _value.Deserialize(TypeInfo<T>(options))!;
    }

    private static JsonTypeInfo<T> TypeInfo<T>(JsonSerializerOptions options) => options.GetTypeInfo<T>();
}
