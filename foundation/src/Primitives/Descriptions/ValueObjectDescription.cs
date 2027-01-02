namespace Rocket.Surgery.LaunchPad.Primitives.Descriptions;

/// <summary>
///     What an integration needs to know about one value object: the type and the values it holds, in declaration order.
/// </summary>
/// <param name="Type">The value object.</param>
/// <param name="Properties">The names of the values it holds.</param>
[PublicAPI]
public sealed record ValueObjectDescription(Type Type, IReadOnlyList<string> Properties)
{
    /// <summary>
    ///     The values it holds, with their types, in declaration order: what an integration describes the value object with, as its own
    ///     JSON converter writes it, so the serializer's metadata says nothing of its values.
    /// </summary>
    public IReadOnlyList<ValueObjectMemberDescription> Members { get; init; } = [];
}
