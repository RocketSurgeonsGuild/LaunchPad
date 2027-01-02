namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The code and message of a rule, on the method that checks it. The message's placeholders are <c>{Name}</c>, <c>{Value}</c> and the
///     method's parameters after the value, with a capital: a <c>max</c> parameter is <c>{Max}</c>.
/// </summary>
/// <param name="code">The code of the rule's failures.</param>
/// <param name="message">The message template of the rule's failures.</param>
[PublicAPI]
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class RuleDefaultsAttribute(string code, string message) : Attribute
{
    /// <summary>
    ///     The code of the rule's failures.
    /// </summary>
    public string Code { get; } = code;

    /// <summary>
    ///     The message template of the rule's failures.
    /// </summary>
    public string Message { get; } = message;
}
