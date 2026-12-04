using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it
///     unless it writes a validator by hand.
/// </summary>
/// <remarks>
///     A mutable struct: pass it by <see langword="ref" />.
/// </remarks>
/// <remarks>
///     Creates a sink.
/// </remarks>
/// <param name="messages">What replaces the rules' messages, if anything does.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Advanced)]
public struct ValidationSink(IValidationMessageProvider? messages = null)
{
    private readonly IValidationMessageProvider? _messages = messages;
    private ImmutableArray<ValidationFailure>.Builder? _failures;

    /// <summary>
    ///     The path of the value being validated, which every failure's path starts with. Empty at the root.
    /// </summary>
    public string Path { readonly get => field ?? string.Empty; private set; }

    /// <summary>
    ///     Whether an error has been added.
    /// </summary>
    public bool HasErrors { get; private set; }

    /// <summary>
    ///     The number of failures added so far, of any severity. A chain that stops at its first failure compares it before and after a rule.
    /// </summary>
    public readonly int Count => _failures?.Count ?? 0;

    /// <summary>
    ///     The value of a message's placeholder.
    /// </summary>
    /// <param name="name">The placeholder's name.</param>
    /// <param name="value">Its value.</param>
    /// <returns>The pair <see cref="Add(string,string,string,ValidationSeverity,ReadOnlySpan{KeyValuePair{string,object}})" /> takes.</returns>
    public static KeyValuePair<string, object?> Argument(string name, object? value) => new(name, value);

    /// <summary>
    ///     Moves into a member of the value being validated, so the failures added from here on are under it.
    /// </summary>
    /// <param name="member">The member's name.</param>
    /// <returns>The path to give back to <see cref="Leave" />.</returns>
    public string Enter(string member)
    {
        var previous = Path;
        Path = Combine(previous, member);
        return previous;
    }

    /// <summary>
    ///     Moves into an item of the collection being validated.
    /// </summary>
    /// <param name="index">The item's position.</param>
    /// <returns>The path to give back to <see cref="Leave" />.</returns>
    public string Enter(int index)
    {
        var previous = Path;
        Path = string.Concat(previous, "[", index.ToString(CultureInfo.InvariantCulture), "]");
        return previous;
    }

    /// <summary>
    ///     Moves back to where <see cref="Enter(string)" /> was called.
    /// </summary>
    /// <param name="previous">What <see cref="Enter(string)" /> returned.</param>
    public void Leave(string previous) => Path = previous;

    /// <summary>
    ///     Adds a failure.
    /// </summary>
    /// <param name="member">The member the rule is about, or empty for the value itself.</param>
    /// <param name="code">The rule's code.</param>
    /// <param name="template">The message template.</param>
    /// <param name="severity">How serious the failure is.</param>
    /// <param name="arguments">The values of the template's placeholders.</param>
    public void Add(
        string member,
        string code,
        string template,
        ValidationSeverity severity,
        params ReadOnlySpan<KeyValuePair<string, object?>> arguments
    )
    {
        var message = ValidationMessage.Format(_messages?.GetTemplate(code, template) ?? template, arguments);
        Add(new ValidationFailure(Combine(Path, member), code, message, severity, [.. arguments]));
    }

    /// <summary>
    ///     Adds a failure that is already made. Its path is taken as it is.
    /// </summary>
    /// <param name="failure">The failure.</param>
    public void Add(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        ( _failures ??= ImmutableArray.CreateBuilder<ValidationFailure>() ).Add(failure);
        HasErrors |= failure.Severity == ValidationSeverity.Error;
    }

    /// <summary>
    ///     Adds the failures of another validation, each under the current path.
    /// </summary>
    /// <param name="result">The result of validating the value at the current path.</param>
    public void Add(ValidationResult result)
    {
        foreach (var failure in result.Failures)
        {
            Add(failure with { Path = Combine(Path, failure.Path) });
        }
    }

    /// <summary>
    ///     The result of the validation.
    /// </summary>
    /// <returns>Every failure added.</returns>
    public readonly ValidationResult ToResult() => _failures is null ? ValidationResult.Valid : new(_failures.ToImmutable());

    private static string Combine(string prefix, string member) =>
        prefix.Length == 0 ? member
        : member.Length == 0 ? prefix
        : member[0] == '[' ? string.Concat(prefix, member)
                                 : string.Concat(prefix, ".", member);
}
