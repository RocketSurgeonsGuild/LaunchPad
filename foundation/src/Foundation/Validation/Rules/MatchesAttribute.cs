namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member, a string, must match a regular expression.
/// </summary>
/// <param name="pattern">The pattern. The validator holds it as a <see cref="System.Text.RegularExpressions.Regex" />, interpreted: a pattern in an attribute is out of the regular expression generator's reach.</param>
/// <remarks>
///     The pattern is checked the way the published documents state it, as an ECMA-262 expression: <c>\d</c> is 0 to 9, and <c>$</c> is the end of
///     the value only. One ECMA-262 can't express is left out of them (LPAD3113).
/// </remarks>
[PublicAPI]
[ValidationRule(typeof(Rule), nameof(Rule.MatchesInTime))]
public sealed class MatchesAttribute([StringSyntax(StringSyntaxAttribute.Regex)] string pattern)
    : RuleAttribute
{
    /// <summary>
    ///     The pattern.
    /// </summary>
    public string Pattern { get; } = pattern;

    /// <summary>
    ///     The pattern's options.
    /// </summary>
    public System.Text.RegularExpressions.RegexOptions Options { get; init; }
}
