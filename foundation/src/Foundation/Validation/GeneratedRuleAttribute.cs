using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     On a rule method the generator wrote: the member whose rules it checks, and the rules. The method takes the whole value if
///     <see cref="ReadsValue" /> says so, then the member's value (unless the rules are about the whole value, and
///     <see cref="Member" /> is empty), then the values of the members named by <see cref="Reads" />, then the
///     <see cref="ValidationSink" />: by reference, or by value with a cancellation token when the method is asynchronous and returns it.
/// </summary>
/// <param name="member">The member's name.</param>
/// <param name="rules">The rules, each as its name and its constant arguments: <c>MaxLength(30)</c>.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class GeneratedRuleAttribute(string member, params string[] rules) : Attribute
{
    /// <summary>
    ///     The member's name.
    /// </summary>
    public string Member { get; } = member;

    /// <summary>
    ///     The rules.
    /// </summary>
    public IReadOnlyList<string> Rules { get; } = rules;

    /// <summary>
    ///     The other members of the value the rules read, in the order the method takes them.
    /// </summary>
    public string[] Reads { get; init; } = [];

    /// <summary>
    ///     The name of the function or class validator method the rules were read from. Its value says little; that the generated code
    ///     names the method is what tells the compiler, and a formatter, that a private <c>Validate</c> nobody calls is used.
    /// </summary>
    public string? DeclaredBy { get; init; }

    /// <summary>
    ///     Whether the method takes the whole value first: a rule that calls a method of the value needs it.
    /// </summary>
    public bool ReadsValue { get; init; }
}
