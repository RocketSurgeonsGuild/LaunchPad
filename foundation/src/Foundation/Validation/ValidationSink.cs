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
    // 0 for a sink made without the constructor.
    private readonly int _max = ValidationLimits.Current.MaxFailures;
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
    ///     Whether there were more failures than <see cref="ValidationLimits.MaxFailures" />, so the result ends with an entry that says so.
    /// </summary>
    public bool IsCut { get; private set; }

    /// <summary>
    ///     Whether nothing that is still to be checked can change the answer: the value is rejected, and no more failures fit in the result. The
    ///     generated validators ask before each member and each item of a collection.
    /// </summary>
    public readonly bool IsDone => IsCut && HasErrors;

    /// <summary>
    ///     The number of failures added so far, of any severity, those included that didn't fit in the result. A chain that stops at its first
    ///     failure compares it before and after a rule.
    /// </summary>
    public int Count { get; private set; }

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
        // No one will read the message: only the first error still finds a place in a result that is full.
        if (IsCut && ( HasErrors || severity != ValidationSeverity.Error ))
        {
            Count++;
            return;
        }

        var message = ValidationMessage.Format(_messages?.GetTemplate(code, template) ?? template, arguments);
        Add(new ValidationFailure(Combine(Path, member), code, message, severity, [.. arguments]));
    }

    /// <summary>
    ///     Adds a failure that is already made. Its path is taken as it is. Where the result is full it is left out, unless it is the first error:
    ///     that one takes the place of a warning.
    /// </summary>
    /// <param name="failure">The failure.</param>
    public void Add(ValidationFailure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        Count++;
        var isError = failure.Severity == ValidationSeverity.Error;
        _failures ??= ImmutableArray.CreateBuilder<ValidationFailure>();
        if (_failures.Count < ( _max > 0 ? _max : ValidationLimits.Current.MaxFailures ))
        {
            _failures.Add(failure);
        }
        else
        {
            IsCut = true;
            if (isError && !HasErrors) _failures[^1] = failure;
        }

        HasErrors |= isError;
    }

    /// <summary>
    ///     Adds the failures of another validation, each under the current path.
    /// </summary>
    /// <param name="result">The result of validating the value at the current path.</param>
    public void Add(ValidationResult result)
    {
        foreach (var failure in result.Failures)
        {
            // The entry that says the other result was cut is not a failure: this one ends with its own.
            if (failure.Code == ValidationLimits.MoreFailures)
            {
                IsCut = true;
            }
            else
            {
                Add(failure with { Path = Combine(Path, failure.Path) });
            }
        }
    }

    /// <summary>
    ///     The result of the validation.
    /// </summary>
    /// <returns>Every failure added, or as many as there may be and an entry that says that there are more (<see cref="ValidationLimits.MoreFailures" />).</returns>
    public readonly ValidationResult ToResult()
    {
        if (_failures is null) return ValidationResult.Valid;
        if (!IsCut) return new(_failures.ToImmutable());
        var message = _messages?.GetTemplate(ValidationLimits.MoreFailures, ValidationLimits.MoreFailuresMessage);
        return new(_failures.ToImmutable().Add(ValidationLimits.More(HasErrors ? ValidationSeverity.Error : ValidationSeverity.Warning, message)));
    }

    private static string Combine(string prefix, string member) =>
        prefix.Length == 0 ? member
        : member.Length == 0 ? prefix
        : member[0] == '[' ? string.Concat(prefix, member)
                                 : string.Concat(prefix, ".", member);
}
