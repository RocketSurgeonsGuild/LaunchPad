namespace Rocket.Surgery.LaunchPad.Primitives.Descriptions;

/// <summary>
///     Does something with a domain primitive known by its generic arguments, such as building a converter for it.
/// </summary>
/// <typeparam name="TResult">What the visitor returns.</typeparam>
[PublicAPI]
public interface IDomainPrimitiveVisitor<out TResult>
{
    /// <summary>
    ///     Visits one domain primitive.
    /// </summary>
    /// <param name="description">Its description.</param>
    /// <typeparam name="TPrimitive">The domain primitive.</typeparam>
    /// <typeparam name="TValue">Its value.</typeparam>
    /// <returns>The result.</returns>
    TResult Visit<TPrimitive, TValue>(DomainPrimitiveDescription<TPrimitive, TValue> description)
        where TPrimitive : IDomainPrimitive<TPrimitive, TValue>
        where TValue : notnull;
}
