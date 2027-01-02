namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must not be the default of its type.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.NotDefault))]
public sealed class NotDefaultAttribute : RuleAttribute;
