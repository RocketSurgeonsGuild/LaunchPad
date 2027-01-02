using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The key a caller sends with each try of a request that must not run twice (docs/adr/0016-idempotency-is-a-mediator-behavior.md). A type
///     of its own, so that no other text of a request is taken for it.
/// </summary>
/// <remarks>
///     <para>
///         It is the text the caller sent without the white space around it. The default value is no key: a header without a value, or a
///         string of a <c>.proto</c> that wasn't set.
///     </para>
///     <para>
///         Making one never fails, as it is made where a request is read, and every transport would say something else of a value it can't
///         read. <see cref="Problem" /> says what is wrong with a key, and the idempotency behavior answers a request that has such a key with
///         the <see cref="UnprocessableEntity" /> case of its response, so the handler does not run.
///     </para>
///     <para>It is written as a JSON string, and read from and written to text as the key itself.</para>
/// </remarks>
[PublicAPI]
[JsonConverter(typeof(IdempotencyKeyJsonConverter))]
public readonly record struct IdempotencyKey : ISpanParsable<IdempotencyKey>
{
    /// <summary>The most characters a key may have.</summary>
    public const int MaxLength = 255;

    private readonly string? _value;

    /// <summary>Makes the key of a text a caller sent.</summary>
    /// <param name="value">The text. Null, an empty text and white space are no key.</param>
    public IdempotencyKey(string? value) => _value = value?.Trim() is { Length: > 0 } text ? text : null;

    /// <summary>The key, or an empty text for none.</summary>
    public string Value => _value ?? "";

    /// <summary>Whether this is no key.</summary>
    public bool IsDefault => _value is null;

    /// <summary>
    ///     What is wrong with the key, or null for one that is taken, and for none: it has more than <see cref="MaxLength" /> characters or a
    ///     control character in it, or isn't valid Unicode text.
    /// </summary>
    public string? Problem
    {
        get
        {
            if (_value is not { } value) return null;
            if (value.Length > MaxLength) return "The idempotency key is longer than 255 characters.";
            for (var index = 0; index < value.Length; index++)
            {
                if (char.IsControl(value[index])) return "The idempotency key has a control character in it.";
            }

            return IdempotencyKeys.IsBroken(value) ? "The idempotency key is not valid Unicode text." : null;
        }
    }

    /// <summary>
    ///     Makes the key of a text. Any text becomes a key, as each transport and mapper has one, and a key never becomes text by itself.
    /// </summary>
    /// <param name="value">The text.</param>
    public static implicit operator IdempotencyKey(string? value) => new(value);

    /// <summary>The text of a key.</summary>
    /// <param name="key">The key.</param>
    public static explicit operator string(IdempotencyKey key) => key.Value;

    /// <summary>Makes the key of a text, which a serializer that knows no more of a type than its text looks for.</summary>
    /// <param name="s">The text.</param>
    /// <returns>The key.</returns>
    public static IdempotencyKey Parse(string s) => new(s);

    /// <inheritdoc />
    public static IdempotencyKey Parse(string s, IFormatProvider? provider) => new(s);

    /// <inheritdoc />
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out IdempotencyKey result)
    {
        result = new(s);
        return s is { };
    }

    /// <inheritdoc />
    public static IdempotencyKey Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => new(s.ToString());

    /// <inheritdoc />
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out IdempotencyKey result)
    {
        result = new(s.ToString());
        return true;
    }

    /// <summary>The key.</summary>
    /// <returns>The key, or an empty text for none.</returns>
    public override string ToString() => Value;
}

/// <summary>Writes an <see cref="IdempotencyKey" /> as a JSON string, and no key as an empty one.</summary>
[PublicAPI]
public sealed class IdempotencyKeyJsonConverter : JsonConverter<IdempotencyKey>
{
    /// <inheritdoc />
    public override IdempotencyKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => new(reader.GetString());

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, IdempotencyKey value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.Value);
    }
}
