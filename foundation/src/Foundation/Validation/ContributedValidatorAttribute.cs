using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Validation;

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
