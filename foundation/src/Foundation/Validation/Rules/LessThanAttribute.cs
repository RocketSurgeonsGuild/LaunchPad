namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be less than a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.LessThan))]
public sealed class LessThanAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public LessThanAttribute() { }

    /// <inheritdoc />
    public LessThanAttribute(object value) : base(value) { }
}
