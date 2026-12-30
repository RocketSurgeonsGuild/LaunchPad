using System.Collections.Immutable;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     What validating a value found: every rule it did not meet. A result with no <see cref="ValidationSeverity.Error" /> is valid, whatever
///     warnings and information it carries.
/// </summary>
[PublicAPI]
public readonly record struct ValidationResult
{

    /// <summary>
    ///     Creates a result from the failures found.
    /// </summary>
    /// <param name="failures">The failures.</param>
    public ValidationResult(ImmutableArray<ValidationFailure> failures)
    {
        Failures = failures;
        var valid = true;
        if (!failures.IsDefaultOrEmpty)
        {
            foreach (var failure in failures)
            {
                if (failure.Severity != ValidationSeverity.Error) continue;
                valid = false;
                break;
            }
        }

        IsInvalid = !valid;
    }

    /// <summary>
    ///     A result with no failures.
    /// </summary>
    public static ValidationResult Valid => default;

    /// <summary>
    ///     Every failure, of any severity, in the order the rules ran.
    /// </summary>
    public ImmutableArray<ValidationFailure> Failures => field.IsDefault ? [] : field;

    /// <summary>
    ///     Whether no failure is an <see cref="ValidationSeverity.Error" />.
    /// </summary>
    public bool IsValid => !IsInvalid;

    /// <summary>
    ///     Whether any failure is an <see cref="ValidationSeverity.Error" />.
    /// </summary>
    public bool IsInvalid { get; }

    /// <summary>
    ///     Throws when the value was not valid.
    /// </summary>
    /// <returns>This result, which may still hold warnings and information.</returns>
    /// <exception cref="ValidationFailedException">The result has an error.</exception>
    public ValidationResult ThrowIfInvalid() => IsInvalid ? throw new ValidationFailedException(this) : this;

    /// <summary>
    ///     The failures that are errors.
    /// </summary>
    public IEnumerable<ValidationFailure> Errors => Failures.Where(static z => z.Severity == ValidationSeverity.Error);

    /// <summary>
    ///     The error case a request that was not valid is answered with: the errors, by the path of their member and in the order the rules ran.
    ///     Warnings and information are not in it.
    /// </summary>
    /// <returns>The error case.</returns>
    public UnprocessableEntity ToUnprocessableEntity() =>
        new("One or more validation errors occurred.")
        {
            Errors = Errors.GroupBy(static failure => failure.Path, StringComparer.Ordinal)
                           .ToDictionary(static errors => errors.Key, static errors => errors.Select(Error).ToArray(), StringComparer.Ordinal),
        };

    // Without the value: the client sent it, it may be a password, and that of a rule about the whole request is everything the server knows of it.
    private static ValidationError Error(ValidationFailure failure)
    {
        var arguments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, value) in failure.Arguments)
        {
            if (name != "Value" && ValidationJson.Format(value) is { } text) arguments[name] = text;
        }

        return new(failure.Code, failure.Message) { Arguments = arguments };
    }

    /// <inheritdoc />
    public bool Equals(ValidationResult other) => Failures.SequenceEqual(other.Failures);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var failure in Failures)
        {
            hash.Add(failure);
        }

        return hash.ToHashCode();
    }
}
