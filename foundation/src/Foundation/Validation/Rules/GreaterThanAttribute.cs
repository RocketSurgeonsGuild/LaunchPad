namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be greater than a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.GreaterThan))]
public sealed class GreaterThanAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public GreaterThanAttribute() { }

    /// <inheritdoc />
    public GreaterThanAttribute(object value) : base(value) { }
}
