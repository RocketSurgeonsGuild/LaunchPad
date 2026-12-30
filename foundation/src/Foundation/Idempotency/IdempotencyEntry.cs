using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What the idempotency behavior keeps in the <see cref="IIdempotencyStore" /> for a key: the hash of the request that first sent it, and
///     either that the request is still running or the response it was answered with (an <see cref="IdempotentResponse" />).
/// </summary>
[PublicAPI]
public readonly struct IdempotencyEntry
{
    private IdempotencyEntry(string? hash, ReadOnlyMemory<byte>? response)
    {
        Hash = hash;
        Response = response;
    }

    /// <summary>The hash of the request that first sent the key, or null when the entry is not one the behavior wrote.</summary>
    public string? Hash { get; }

    /// <summary>The stored response, or null while the request that first sent the key is still running.</summary>
    public ReadOnlyMemory<byte>? Response { get; }

    /// <summary>
    ///     The entry of a key whose request is still running. No two are the same, so that a request knows its own entry from that of the same
    ///     request sent again.
    /// </summary>
    /// <param name="hash">The request's hash.</param>
    /// <returns>The entry.</returns>
    public static byte[] Running(string hash) => Write(hash, null);

    /// <summary>The entry of a key whose first request was answered.</summary>
    /// <param name="hash">The request's hash.</param>
    /// <param name="response">The response, as <see cref="IIdempotentRequest{TRequest,TResponse}.Write" /> wrote it.</param>
    /// <returns>The entry.</returns>
    public static byte[] Answered(string hash, ReadOnlyMemory<byte> response) => Write(hash, response);

    /// <summary>Opens a stored entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The entry; its <see cref="Hash" /> is null when it is not one the behavior wrote.</returns>
    public static IdempotencyEntry Open(ReadOnlyMemory<byte> entry)
    {
        try
        {
            using var document = JsonDocument.Parse(entry);
            var root = document.RootElement;
            return root.ValueKind != JsonValueKind.Object
             || !root.TryGetProperty("hash", out var hash)
             || hash.ValueKind != JsonValueKind.String
             || !root.TryGetProperty("response", out var response)
                ? default
                : new(
                hash.GetString(),
                response.ValueKind == JsonValueKind.Null ? (ReadOnlyMemory<byte>?)null : Encoding.UTF8.GetBytes(response.GetRawText())
            );
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>
    ///     A hash of a request's JSON, written through the application's JSON options, without the property of its key: SHA-256 of the
    ///     remaining JSON, as base 64.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="keyProperty">The JSON name of the request's <c>[IdempotencyKey]</c> member.</param>
    /// <param name="options">The application's JSON options, which must have the request's metadata.</param>
    /// <typeparam name="T">The request's type.</typeparam>
    /// <returns>The hash.</returns>
    public static string HashOf<T>(T request, string keyProperty, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var json = JsonSerializer.SerializeToUtf8Bytes(request, options.GetTypeInfo<T>());
        using var document = JsonDocument.Parse(json);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                writer.WriteStartObject();
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.NameEquals(keyProperty)) continue;
                    property.WriteTo(writer);
                }

                writer.WriteEndObject();
            }
            else
            {
                document.RootElement.WriteTo(writer);
            }
        }

        return Convert.ToBase64String(SHA256.HashData(buffer.WrittenSpan));
    }

    private static byte[] Write(string hash, ReadOnlyMemory<byte>? response)
    {
        ArgumentNullException.ThrowIfNull(hash);
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("hash", hash);
            writer.WritePropertyName("response");
            if (response is { } value) writer.WriteRawValue(value.Span);
            else writer.WriteNullValue();
            if (response is null) writer.WriteString("run", Guid.NewGuid());
            writer.WriteEndObject();
        }

        return buffer.WrittenSpan.ToArray();
    }
}
