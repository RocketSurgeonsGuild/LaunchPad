namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The base of the attributes that put a rule on a member. Each has the name of the rule a <c>Validate</c> function declares with
///     <see cref="IMemberRules{T,TMember}" />, and checks the same thing. An application's own derive from it and carry a
///     <see cref="ValidationRuleAttribute" />.
/// </summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = true)]
public abstract class RuleAttribute : Attribute
{
    /// <summary>
    ///     The message template of the rule's failures, in place of the rule's own.
    /// </summary>
    public string? Message { get; init; }

    /// <summary>
    ///     The code of the rule's failures, in place of the rule's own.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    ///     How serious the rule's failures are.
    /// </summary>
    public ValidationSeverity Severity { get; init; }
}
