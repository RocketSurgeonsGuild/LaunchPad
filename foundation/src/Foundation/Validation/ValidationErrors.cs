using System.Text;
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
    /// <summary>
    ///     The value of gRPC's <c>validation-failures-bin</c> trailer: a JSON array with an object for each error, of its <c>path</c>,
    ///     <c>code</c>, <c>message</c> and <c>arguments</c>.
    /// </summary>
    /// <param name="errors">The errors of the case, by path.</param>
    /// <returns>The UTF-8 bytes, or <see langword="null" /> where the case has no errors and needs no trailer.</returns>
    public static byte[]? ToUtf8Json(IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        if (errors is not { Count: > 0 }) return null;
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartArray();
            foreach (var (path, member) in errors)
            {
                foreach (var error in member)
                {
                    writer.WriteStartObject();
                    writer.WriteString("path", path);
                    writer.WriteString("code", error.Code);
                    writer.WriteString("message", error.Message);
                    writer.WriteStartObject("arguments");
                    foreach (var (name, value) in error.Arguments)
                    {
                        writer.WriteString(name, value);
                    }

                    writer.WriteEndObject();
                    writer.WriteEndObject();
                }
            }

            writer.WriteEndArray();
        }

        return stream.ToArray();
    }

    /// <summary>
    ///     The detail of a gRPC status, for a person who doesn't read the trailer: the case's own detail, then a line for each error
    ///     (<c>Stages[2].Thrust: Thrust must be greater than 0</c>).
    /// </summary>
    /// <param name="detail">The detail of the case.</param>
    /// <param name="errors">The errors of the case, by path.</param>
    /// <returns>The text, or <see langword="null" /> where the case has neither.</returns>
    public static string? Describe(string? detail, IReadOnlyDictionary<string, ValidationError[]>? errors)
    {
        var text = new StringBuilder(detail);
        foreach (var (path, member) in errors ?? new Dictionary<string, ValidationError[]>())
        {
            foreach (var error in member)
            {
                if (text.Length > 0) text.Append('\n');
                if (path.Length > 0) text.Append(path).Append(": ");
                text.Append(error.Message);
            }
        }

        return text.Length == 0 ? null : text.ToString();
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
}
