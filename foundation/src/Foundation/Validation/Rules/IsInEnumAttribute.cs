namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be a value its enumeration names.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.IsInEnum))]
public sealed class IsInEnumAttribute : RuleAttribute;
