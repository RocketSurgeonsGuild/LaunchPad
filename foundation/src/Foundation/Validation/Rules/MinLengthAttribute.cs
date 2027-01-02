namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member, a string or a collection, must have at least this many characters or items.
/// </summary>
/// <param name="min">The length.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MinLength))]
public sealed class MinLengthAttribute(int min) : RuleAttribute
{
    /// <summary>
    ///     The length.
    /// </summary>
    public int Min { get; } = min;
}
