using System.Collections.Immutable;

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
