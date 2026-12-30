namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Replaces the messages of rules, by code: an application registers one to reword or translate them without changing a rule.
/// </summary>
[PublicAPI]
public interface IValidationMessageProvider
{
    /// <summary>
    ///     The message template to use for a rule, or <see langword="null" /> to keep the rule's own.
    /// </summary>
    /// <param name="code">The rule's code.</param>
    /// <param name="defaultTemplate">The rule's own template, with its placeholders (<c>{Name}</c>, <c>{Value}</c>, <c>{Max}</c>, ...).</param>
    /// <returns>A template with the same placeholders, or <see langword="null" />.</returns>
    string? GetTemplate(string code, string defaultTemplate);
}
