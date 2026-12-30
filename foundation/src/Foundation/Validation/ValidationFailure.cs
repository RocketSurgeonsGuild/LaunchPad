using System.Collections.Immutable;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     One rule a value did not meet.
/// </summary>
/// <param name="Path">The member the rule is about, from the validated value: <c>Stages[2].Thrust</c>. Empty for a rule about the whole value.</param>
/// <param name="Code">The rule's code, which stays the same whatever the message says: <c>MaxLength</c>.</param>
/// <param name="Message">The message, with its placeholders filled in.</param>
/// <param name="Severity">How serious the failure is.</param>
/// <param name="Arguments">The values of the message's placeholders, by name, for a caller that writes the message itself.</param>
[PublicAPI]
public sealed record ValidationFailure(
    string Path,
    string Code,
    string Message,
    ValidationSeverity Severity,
    ImmutableArray<KeyValuePair<string, object?>> Arguments
)
{
    /// <summary>
    ///     Creates a failure with no placeholder values.
    /// </summary>
    /// <param name="path">The member the rule is about.</param>
    /// <param name="code">The rule's code.</param>
    /// <param name="message">The message.</param>
    /// <param name="severity">How serious the failure is.</param>
    public ValidationFailure(string path, string code, string message, ValidationSeverity severity = ValidationSeverity.Error)
        : this(path, code, message, severity, []) { }

    /// <summary>
    ///     The failure as every transport tells its client: without the value, which the client sent, may be a password, and for a rule about the
    ///     whole request is everything in it.
    /// </summary>
    /// <returns>The code, the message and the values of the message's other placeholders as text.</returns>
    public ValidationError ToValidationError()
    {
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in Arguments)
        {
            if (name != "Value" && ValidationJson.Format(value) is { } text) arguments[name] = text;
        }

        return new(Code, Message) { Arguments = arguments };
    }
}
