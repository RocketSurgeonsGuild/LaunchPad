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
