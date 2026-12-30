using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Failures as JSON, written without a serializer: what a transport sends where it has no shape of its own for them (an HTTP header, a
///     gRPC trailer). Each failure is an object of its <c>path</c>, <c>code</c>, <c>message</c>, <c>severity</c> and <c>arguments</c>, the
///     values of the message's placeholders as text, without the value the client sent.
/// </summary>
[PublicAPI]
public static class ValidationJson
{
    /// <summary>
    ///     The value of a message's placeholder as text a client can read back: a number or a date in its invariant form.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text, or <see langword="null" /> for no value.</returns>
    public static string? Format(object? value) => value switch
    {
        null => null,
        string text => text,
        bool flag => flag ? "true" : "false",
        DateTime or DateTimeOffset or DateOnly or TimeOnly => ( (IFormattable)value ).ToString("O", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    /// <summary>
    ///     Writes failures as a JSON array.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="failures">The failures.</param>
    public static void Write(Utf8JsonWriter writer, IEnumerable<ValidationFailure> failures)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(failures);
        writer.WriteStartArray();
        foreach (var failure in failures)
        {
            Write(writer, failure);
        }

        writer.WriteEndArray();
    }

    /// <summary>
    ///     Failures as the UTF-8 bytes of a JSON array, for gRPC's <c>validation-notices-bin</c> trailer.
    /// </summary>
    /// <param name="failures">The failures.</param>
    /// <param name="limits">
    ///     With them, there are no more than fit in <see cref="ValidationLimits.MaxNoticesSize" /> once gRPC has written the bytes in base 64.
    /// </param>
    /// <returns>The bytes.</returns>
    public static byte[] ToUtf8Bytes(IEnumerable<ValidationFailure> failures, ValidationLimits? limits = null) =>
        ToJson(failures, limits is null ? int.MaxValue : BeforeBase64(limits.MaxNoticesSize));

    /// <summary>
    ///     Failures as a JSON array in ASCII, for the <c>Validation-Notices</c> header: every other character is escaped.
    /// </summary>
    /// <param name="failures">The failures.</param>
    /// <param name="limits">With them, there are no more than fit in <see cref="ValidationLimits.MaxNoticesSize" />.</param>
    /// <returns>The text.</returns>
    public static string ToText(IEnumerable<ValidationFailure> failures, ValidationLimits? limits = null) =>
        Encoding.ASCII.GetString(ToJson(failures, limits?.MaxNoticesSize ?? int.MaxValue));

    /// <summary>How many bytes there can be for a size in base 64.</summary>
    internal static int BeforeBase64(int size) => size / 4 * 3;

    private static byte[] ToJson(IEnumerable<ValidationFailure> failures, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(failures);
        return LimitedText.Json(
            failures.Select(static failure => (failure, failure.Code == ValidationLimits.MoreFailures)),
            Write,
            ValidationLimits.More(ValidationSeverity.Warning),
            maxSize
        );
    }

    private static void Write(Utf8JsonWriter writer, ValidationFailure failure)
    {
        writer.WriteStartObject();
        writer.WriteString("path", failure.Path);
        writer.WriteString("code", failure.Code);
        writer.WriteString("message", failure.Message);
        writer.WriteString("severity", failure.Severity.ToString());
        writer.WriteStartObject("arguments");
        foreach (var argument in failure.ToValidationError().Arguments)
        {
            writer.WriteString(argument.Key, argument.Value);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}
