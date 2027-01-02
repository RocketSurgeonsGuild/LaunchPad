using Rocket.Surgery.LaunchPad.Primitives.Descriptions;

namespace Rocket.Surgery.LaunchPad.Primitives;

/// <summary>
///     A value object: a domain primitive that holds several values, validated together.
/// </summary>
/// <typeparam name="TSelf">The value object.</typeparam>
[PublicAPI]
public interface IValueObject<TSelf> : IDomainPrimitive<TSelf>
    where TSelf : IValueObject<TSelf>
{
    /// <summary>
    ///     What an integration needs to know about the value object: the values it holds.
    /// </summary>
    abstract static ValueObjectDescription Description { get; }
}
