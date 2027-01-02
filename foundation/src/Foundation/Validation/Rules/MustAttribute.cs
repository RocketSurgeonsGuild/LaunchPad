namespace Rocket.Surgery.LaunchPad.Validation.Rules;

/// <summary>
///     The member must pass a method of the type that declares it: one that takes the member's value, or the whole value and the member's, and
///     returns <see cref="bool" />, or a <c>ValueTask&lt;bool&gt;</c> for an asynchronous rule.
/// </summary>
/// <param name="method">The method's name: <c>nameof(IsAssigned)</c>.</param>
[PublicAPI]
public sealed class MustAttribute(string method) : RuleAttribute
{
    /// <summary>
    ///     The method's name.
    /// </summary>
    public string Method { get; } = method;
}
