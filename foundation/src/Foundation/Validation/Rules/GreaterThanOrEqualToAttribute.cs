namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be greater than or equal to a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.GreaterThanOrEqualTo))]
public sealed class GreaterThanOrEqualToAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public GreaterThanOrEqualToAttribute() { }

    /// <inheritdoc />
    public GreaterThanOrEqualToAttribute(object value) : base(value) { }
}
