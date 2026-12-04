using System.Globalization;
using System.Text;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The rules of a type's members, as data: what describes them where nothing is validated, an OpenAPI schema for one. The generator
///     writes one for every validator, with the rules of what the type derives from, and the registration adds it to the services.
/// </summary>
/// <param name="type">The type validated.</param>
/// <param name="members">Its members that have rules.</param>
[PublicAPI]
public sealed class ValidationManifest(Type type, params ValidatedMember[] members)
{
    /// <summary>
    ///     The type validated.
    /// </summary>
    public Type Type { get; } = type;

    /// <summary>
    ///     Its members that have rules.
    /// </summary>
    public IReadOnlyList<ValidatedMember> Members { get; } = members;
}

/// <summary>
///     A member and its rules.
/// </summary>
/// <param name="name">The member's name.</param>
/// <param name="rules">
///     The rules, each as its name and arguments: <c>MaxLength(30)</c>. <c>each</c> before one says it is about the items of a
///     collection, <c>when</c> that it does not always reject the value: it is under a condition, or it is a warning.
/// </param>
[PublicAPI]
public sealed class ValidatedMember(string name, params string[] rules)
{
    /// <summary>
    ///     The member's name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     The rules.
    /// </summary>
    public IReadOnlyList<ValidatedRule> Rules { get; } = [.. rules.Select(ValidatedRule.Parse),];
}

/// <summary>
///     One rule of a member.
/// </summary>
/// <param name="Name">The rule: <c>MaxLength</c>.</param>
/// <param name="Arguments">Its arguments as they were written: a number, a string in quotes, or an expression.</param>
/// <param name="ForEachItem">Whether the rule is about each item of the member, a collection.</param>
/// <param name="IsConditional">Whether a value that does not meet the rule may still be accepted: the rule has a condition, or is not an error.</param>
[PublicAPI]
public sealed record ValidatedRule(string Name, IReadOnlyList<string> Arguments, bool ForEachItem, bool IsConditional)
{
    /// <summary>
    ///     Reads a rule as the manifest states it.
    /// </summary>
    /// <param name="text">The rule: <c>each MaxLength(30)</c>.</param>
    /// <returns>The rule.</returns>
    public static ValidatedRule Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var each = false;
        var conditional = false;
        for (var found = true; found;)
        {
            found = false;
            if (text.StartsWith("each ", StringComparison.Ordinal))
            {
                each = found = true;
                text = text[5..];
            }
            else if (text.StartsWith("when ", StringComparison.Ordinal))
            {
                conditional = found = true;
                text = text[5..];
            }
        }

        var open = text.IndexOf('(', StringComparison.Ordinal);
        if (open < 0 || !text.EndsWith(')')) return new(text, [], each, conditional);

        var arguments = new List<string>();
        var current = new StringBuilder();
        var depth = 0;
        var quoted = false;
        var inner = text.AsSpan(open + 1, text.Length - open - 2);
        for (var i = 0; i < inner.Length; i++)
        {
            var character = inner[i];
            if (quoted)
            {
                current.Append(character);
                if (character == '\\' && i + 1 < inner.Length) current.Append(inner[++i]);
                else if (character == '"') quoted = false;
                continue;
            }

            switch (character)
            {
                case '"':
                    quoted = true;
                    current.Append(character);
                    break;
                case '(' or '[' or '{':
                    depth++;
                    current.Append(character);
                    break;
                case ')' or ']' or '}':
                    depth--;
                    current.Append(character);
                    break;
                case ',' when depth == 0:
                    arguments.Add(current.ToString().Trim());
                    current.Clear();
                    break;
                default:
                    current.Append(character);
                    break;
            }
        }

        if (current.Length > 0) arguments.Add(current.ToString().Trim());
        return new(text[..open], arguments, each, conditional);
    }

    /// <summary>
    ///     Reads an argument that is a number.
    /// </summary>
    /// <param name="index">Which argument.</param>
    /// <param name="value">The number.</param>
    /// <returns>Whether the argument is a number: one that names another member, or is an expression, is not.</returns>
    public bool TryGetNumber(int index, out double value)
    {
        value = 0;
        return index < Arguments.Count
         && double.TryParse(Arguments[index].TrimEnd('m', 'M', 'd', 'D', 'f', 'F', 'l', 'L', 'u', 'U'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    ///     Reads an argument that is text in quotes.
    /// </summary>
    /// <param name="index">Which argument.</param>
    /// <param name="value">The text, without its quotes and escapes.</param>
    /// <returns>Whether the argument is text in quotes.</returns>
    public bool TryGetText(int index, out string value)
    {
        value = "";
        if (index >= Arguments.Count || Arguments[index] is not ['"', .., '"'] argument || argument.Length < 2) return false;
        var text = new StringBuilder(argument.Length);
        for (var i = 1; i < argument.Length - 1; i++)
        {
            var character = argument[i];
            if (character != '\\' || i + 1 >= argument.Length - 1)
            {
                text.Append(character);
                continue;
            }

            var escaped = argument[++i];
            switch (escaped)
            {
                case 'n':
                    text.Append('\n');
                    break;
                case 'r':
                    text.Append('\r');
                    break;
                case 't':
                    text.Append('\t');
                    break;
                case '0':
                    text.Append('\0');
                    break;
                case 'u' when i + 4 < argument.Length && ushort.TryParse(argument.AsSpan(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code):
                    text.Append((char)code);
                    i += 4;
                    break;
                default:
                    text.Append(escaped);
                    break;
            }
        }

        value = text.ToString();
        return true;
    }
}
