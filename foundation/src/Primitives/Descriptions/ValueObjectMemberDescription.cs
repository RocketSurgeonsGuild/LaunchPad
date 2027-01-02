namespace Rocket.Surgery.LaunchPad.Primitives.Descriptions;

/// <summary>
///     One value a value object holds.
/// </summary>
/// <param name="Name">The name of its property.</param>
/// <param name="Type">The type of the value.</param>
/// <param name="IsNullable">Whether the value may be missing (a nullable reference or value type).</param>
[PublicAPI]
public sealed record ValueObjectMemberDescription(string Name, Type Type, bool IsNullable);
