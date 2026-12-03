namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     Says which method checks a rule. It goes on the two ways a rule is declared: the extension method of
///     <see cref="IMemberRules{T,TMember}" /> a <c>Validate</c> function calls, and the attribute a member carries. The generator writes a call
///     to the method, with the member's value first and then the arguments of the extension method or of the attribute's constructor, in order.
/// </summary>
/// <remarks>
///     This is how an application adds a rule of its own: a <see langword="static" /> method that returns <see cref="bool" /> (or a
///     <c>ValueTask&lt;bool&gt;</c>, for an asynchronous rule) with a <see cref="RuleDefaultsAttribute" />, and an extension method, an attribute or
///     both pointing at it.
/// </remarks>
/// <param name="type">The type that declares the method.</param>
/// <param name="method">The method's name. Its overloads are chosen as C# chooses them, from the member's type and the arguments.</param>
[PublicAPI]
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = false)]
public sealed class ValidationRuleAttribute(Type type, string method) : Attribute
{
    /// <summary>
    ///     The type that declares the method.
    /// </summary>
    public Type Type { get; } = type;

    /// <summary>
    ///     The method's name.
    /// </summary>
    public string Method { get; } = method;
}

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
