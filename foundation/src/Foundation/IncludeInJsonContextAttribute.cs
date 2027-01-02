namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Puts a type in the JSON context LaunchPad generates in the applications that reference this assembly, for a type that crosses the wire as
///     JSON but isn't a mediator request or response.
/// </summary>
[PublicAPI]
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface, Inherited = false)]
public sealed class IncludeInJsonContextAttribute : Attribute;
