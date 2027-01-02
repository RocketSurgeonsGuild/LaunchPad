namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must have the shape of an email address.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.EmailAddress))]
public sealed class EmailAddressAttribute : RuleAttribute;
