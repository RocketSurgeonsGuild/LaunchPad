namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must equal a constant, or another member.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Equal))]
public sealed class EqualAttribute : ComparisonRuleAttribute
{
    /// <summary>
    ///     Compares with the member named by <see cref="ComparisonRuleAttribute.Member" />.
    /// </summary>
    public EqualAttribute() { }

    /// <inheritdoc />
    public EqualAttribute(object value) : base(value) { }
}
