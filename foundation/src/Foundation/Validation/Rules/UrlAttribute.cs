namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must be an absolute <c>http</c> or <c>https</c> URL.
/// </summary>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.Url))]
public sealed class UrlAttribute : RuleAttribute;
