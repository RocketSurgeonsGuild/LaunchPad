namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     A member and its rules.
/// </summary>
/// <param name="name">The member's name.</param>
/// <param name="rules">
///     The rules, each as its name and arguments: <c>MaxLength(30)</c>. <c>each</c> before one says it is about the items of a
///     collection, <c>when</c> that it does not always reject the value: it is under a condition, or it is a warning.
/// </param>
[PublicAPI]
public sealed class ValidatedMember(string name, params string[] rules)
{
    /// <summary>
    ///     The member's name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     The rules.
    /// </summary>
    public IReadOnlyList<ValidatedRule> Rules { get; } = [.. rules.Select(ValidatedRule.Parse),];
}
