using System.Globalization;
using System.Text;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Fills in the placeholders of a message template: <c>{Name}</c>, <c>{Value}</c> and a rule's own, each with an optional format
///     (<c>{Value:C}</c>). <c>{{</c> and <c>}}</c> are literal braces, and a placeholder with no value is left as it is written.
/// </summary>
[PublicAPI]
public static class ValidationMessage
{
    /// <summary>
    ///     Fills in a template.
    /// </summary>
    /// <param name="template">The template.</param>
    /// <param name="arguments">The values of the placeholders, by name.</param>
    /// <returns>The message.</returns>
    public static string Format(string template, ReadOnlySpan<KeyValuePair<string, object?>> arguments)
    {
        ArgumentNullException.ThrowIfNull(template);
        if (!template.Contains('{') && !template.Contains('}')) return template;

        var builder = new StringBuilder(template.Length + 16);
        var span = template.AsSpan();
        var index = 0;
        while (index < span.Length)
        {
            var current = span[index];
            if (current is '{' or '}' && index + 1 < span.Length && span[index + 1] == current)
            {
                builder.Append(current);
                index += 2;
                continue;
            }

            var close = current == '{' ? span[index..].IndexOf('}') : -1;
            if (close < 0)
            {
                builder.Append(current);
                index++;
                continue;
            }

            var placeholder = span.Slice(index + 1, close - 1);
            var colon = placeholder.IndexOf(':');
            var name = colon < 0 ? placeholder : placeholder[..colon];
            if (TryFind(arguments, name, out var value))
            {
                Append(builder, value, colon < 0 ? default : placeholder[( colon + 1 )..]);
            }
            else
            {
                builder.Append(span.Slice(index, close + 1));
            }

            index += close + 1;
        }

        return builder.ToString();
    }

    private static bool TryFind(ReadOnlySpan<KeyValuePair<string, object?>> arguments, ReadOnlySpan<char> name, out object? value)
    {
        foreach (var argument in arguments)
        {
            if (!name.Equals(argument.Key, StringComparison.Ordinal)) continue;
            value = argument.Value;
            return true;
        }

        value = null;
        return false;
    }

    private static void Append(StringBuilder builder, object? value, ReadOnlySpan<char> format)
    {
        switch (value)
        {
            case null:
                break;
            case IFormattable formattable:
                builder.Append(formattable.ToString(format.IsEmpty ? null : format.ToString(), CultureInfo.CurrentCulture));
                break;
            default:
                builder.Append(value);
                break;
        }
    }
}
