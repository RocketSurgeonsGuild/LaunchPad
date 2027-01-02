namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member, a string or a collection, must have a number of characters or items between two bounds.
/// </summary>
/// <param name="min">The least it may have.</param>
/// <param name="max">The most it may have.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Length))]
public sealed class LengthAttribute(int min, int max) : RuleAttribute
{
    /// <summary>
    ///     The least it may have.
    /// </summary>
    public int Min { get; } = min;

    /// <summary>
    ///     The most it may have.
    /// </summary>
    public int Max { get; } = max;
}
