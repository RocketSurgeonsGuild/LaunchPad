namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be less than or equal to a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.LessThanOrEqualTo))]
public sealed class LessThanOrEqualToAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public LessThanOrEqualToAttribute() { }

    /// <inheritdoc />
    public LessThanOrEqualToAttribute(object value) : base(value) { }
}
