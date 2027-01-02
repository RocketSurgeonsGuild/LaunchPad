namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be <see langword="null" />.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Null))]
public sealed class NullAttribute : RuleAttribute;
