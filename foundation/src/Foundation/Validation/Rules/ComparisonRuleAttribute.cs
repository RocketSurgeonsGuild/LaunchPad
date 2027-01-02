namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The base of the rules that compare the member with a constant, or with another member of the same value.
/// </summary>
[PublicAPI]
public abstract class ComparisonRuleAttribute : RuleAttribute
{
    /// <summary>
    ///     Compares with another member.
    /// </summary>
    protected ComparisonRuleAttribute() { }

    /// <summary>
    ///     Compares with a constant.
    /// </summary>
    /// <param name="value">The constant. A string is parsed as the member's type where that isn't a string: a date, a decimal.</param>
    protected ComparisonRuleAttribute(object value) => Value = value;

    /// <summary>
    ///     The constant the member is compared with.
    /// </summary>
    public object? Value { get; }

    /// <summary>
    ///     The name of the member this one is compared with, in place of a constant.
    /// </summary>
    public string? Member { get; init; }
}
