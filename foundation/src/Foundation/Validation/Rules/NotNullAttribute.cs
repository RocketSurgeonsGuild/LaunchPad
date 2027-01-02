namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must not be <see langword="null" />.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotNull))]
public sealed class NotNullAttribute : RuleAttribute;
