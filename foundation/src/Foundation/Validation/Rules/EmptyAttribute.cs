namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be <see langword="null" />, the default of its type, a string of white space or a collection with no items.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Empty))]
public sealed class EmptyAttribute : RuleAttribute;
