using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Validation;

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
