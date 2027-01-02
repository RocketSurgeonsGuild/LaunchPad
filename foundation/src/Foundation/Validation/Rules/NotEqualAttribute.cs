namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must not equal a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotEqual))]
public sealed class NotEqualAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public NotEqualAttribute() { }

    /// <inheritdoc />
    public NotEqualAttribute(object value) : base(value) { }
}
