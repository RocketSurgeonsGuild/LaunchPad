using System.Text.Json;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The errors of an <see cref="Invalid" /> or <see cref="UnprocessableEntity" /> case in the forms gRPC and GraphQL answer them in, which
///     are the same whether the case is a response's or stands for a <see cref="ValidationFailedException" />. HTTP writes the case itself.
/// </summary>
[PublicAPI]
public static class ValidationErrors
{
    private static readonly IReadOnlyDictionary<string, ValidationError[]> NoErrors = new Dictionary<string, ValidationError[]>();

    /// <summary>
    ///     The value of gRPC's <c>validation-failures-bin</c> trailer: a JSON array with an object for each error, of its <c>path</c>,
    ///     <c>code</c>, <c>message</c> and <c>arguments</c>. There are no more than fit in <see cref="ValidationLimits.MaxFailuresSize" />.
    /// </summary>
    /// <param name="errors">The errors of the case, by path.</param>
    /// <returns>The UTF-8 bytes, or <see langword="null" /> where the case has no errors and needs no trailer.</returns>
    public static byte[]? ToUtf8Json(IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        return errors is not { Count: > 0 }
            ? null
            : LimitedText.Json(
            All(errors),
            Write,
            ("", new(ValidationLimits.MoreFailures, ValidationLimits.MoreFailuresMessage)),
            ValidationJson.BeforeBase64(ValidationLimits.Current.MaxFailuresSize)
        );
    }

    /// <summary>
    ///     The detail of a gRPC status, for a person who doesn't read the trailer: the case's own detail, then a line for each error
    ///     (<c>Stages[2].Thrust: Thrust must be greater than 0</c>), no more than fit in <see cref="ValidationLimits.MaxDetailSize" />. A detail that
    ///     leaves the errors no room is shortened.
    /// </summary>
    /// <param name="detail">The detail of the case.</param>
    /// <param name="errors">The errors of the case, by path.</param>
    /// <returns>The text, or <see langword="null" /> where the case has neither.</returns>
    public static string? Describe(string? detail, IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        return LimitedText.Lines(
            string.IsNullOrEmpty(detail) ? null : detail,
            [.. All(errors ?? NoErrors).Select(static z => (z.Item.Path.Length == 0 ? z.Item.Error.Message : z.Item.Path + ": " + z.Item.Error.Message, z.IsMore))],
            ValidationLimits.MoreFailuresMessage,
            ValidationLimits.Current.MaxDetailSize
        );
    }

    /// <summary>
    ///     The <c>errors</c> extension of a GraphQL error: the same object as HTTP's <c>errors</c>, made of dictionaries, which are what a GraphQL
    ///     server writes without knowing the type.
    /// </summary>
    /// <param name="errors">The errors of the case, by path.</param>
    /// <returns>A list of objects for each path.</returns>
    public static IReadOnlyDictionary<string, object?> ToExtension(IReadOnlyDictionary<string, ValidationError[]> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors.ToDictionary(
            static member => member.Key,
            static object? (member) => Array.ConvertAll<ValidationError, object?>(
                member.Value,
                static error => new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["code"] = error.Code,
                    ["message"] = error.Message,
                    ["arguments"] = error.Arguments.ToDictionary(static argument => argument.Key, static object? (argument) => argument.Value, StringComparer.Ordinal),
                }
            ),
            StringComparer.Ordinal
        );
    }

    private static IEnumerable<((string Path, ValidationError Error) Item, bool IsMore)> All(IReadOnlyDictionary<string, ValidationError[]> errors) =>
        errors.SelectMany(static member => member.Value.Select(error => ((member.Key, error), error.Code == ValidationLimits.MoreFailures)));

    private static void Write(Utf8JsonWriter writer, (string Path, ValidationError Error) item)
    {
        writer.WriteStartObject();
        writer.WriteString("path", item.Path);
        writer.WriteString("code", item.Error.Code);
        writer.WriteString("message", item.Error.Message);
        writer.WriteStartObject("arguments");
        foreach (var (name, value) in item.Error.Arguments)
        {
            writer.WriteString(name, value);
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }
}
