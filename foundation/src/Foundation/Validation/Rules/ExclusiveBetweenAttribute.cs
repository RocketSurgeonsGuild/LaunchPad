namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be between two constants, neither of which it may equal.
/// </summary>
/// <param name="min">The lower bound. A string is parsed as the member's type where that isn't a string.</param>
/// <param name="max">The upper bound.</param>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.ExclusiveBetween))]
public sealed class ExclusiveBetweenAttribute(object min, object max) : RuleAttribute
{
    /// <summary>
    ///     The lower bound.
    /// </summary>
    public object Min { get; } = min;

    /// <summary>
    ///     The upper bound.
    /// </summary>
    public object Max { get; } = max;
}
