using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     On a validator the generator wrote: the type it validates. With the <see cref="GeneratedRuleAttribute" /> of its rule methods it is the
///     rule manifest, which the generator reads from referenced assemblies in place of their source.
/// </summary>
/// <param name="type">The type validated.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class GeneratedValidatorAttribute(Type type) : Attribute
{
    /// <summary>
    ///     The type validated.
    /// </summary>
    public Type Type { get; } = type;
}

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

/// <summary>
///     On an assembly the generator wrote validators into: the class that registers them, which the assemblies that reference this one call.
/// </summary>
/// <param name="registration">The class with the method that registers the assembly's validators.</param>
/// <param name="method">The method's name.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ValidatorAssemblyAttribute(Type registration, string method) : Attribute
{
    /// <summary>
    ///     The class with the method that registers the assembly's validators.
    /// </summary>
    public Type Registration { get; } = registration;

    /// <summary>
    ///     The method's name.
    /// </summary>
    public string Method { get; } = method;
}

/// <summary>
///     On an assembly that declares rules for a type of another assembly: the validator the generator wrote for them. The assemblies that
///     reference this one run it with the type's other validators.
/// </summary>
/// <param name="type">The type validated.</param>
/// <param name="validator">The validator with the rules this assembly declares for it.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ContributedValidatorAttribute(Type type, Type validator) : Attribute
{
    /// <summary>
    ///     The type validated.
    /// </summary>
    public Type Type { get; } = type;

    /// <summary>
    ///     The validator with the rules this assembly declares for it.
    /// </summary>
    public Type Validator { get; } = validator;
}
