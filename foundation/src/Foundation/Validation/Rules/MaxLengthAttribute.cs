namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member, a string or a collection, must have at most this many characters or items.
/// </summary>
/// <param name="max">The length.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MaxLength))]
public sealed class MaxLengthAttribute(int max) : RuleAttribute
{
    /// <summary>
    ///     The length.
    /// </summary>
    public int Max { get; } = max;
}
