namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Declares the rules of <typeparamref name="T" /> in a <c>Validate</c> function or an <see cref="IValidatorDefinition{T}" />. Nothing implements it:
///     the generator reads the calls made on it and writes the checks they describe.
/// </summary>
/// <typeparam name="T">The type the rules are for.</typeparam>
[PublicAPI]
public interface IValidationBuilder<T>
{
    /// <summary>
    ///     Starts the rules of one member, or of the whole value with <c>x => x</c>.
    /// </summary>
    /// <param name="member">The member: <c>x => x.Name</c>.</param>
    /// <typeparam name="TMember">The member's type.</typeparam>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> Ensure<TMember>(Func<T, TMember> member);

    /// <summary>
    ///     Starts the rules of each item of a collection.
    /// </summary>
    /// <param name="items">The collection: <c>x => x.Tags</c>.</param>
    /// <typeparam name="TItem">The items' type.</typeparam>
    /// <returns>The rules of each item.</returns>
    IMemberRules<T, TItem> EnsureEach<TItem>(Func<T, IEnumerable<TItem>?> items);

    /// <summary>
    ///     Declares the rules of each item of a collection, member by member.
    /// </summary>
    /// <param name="items">The collection: <c>x => x.Stages</c>.</param>
    /// <param name="rules">The rules of an item.</param>
    /// <typeparam name="TItem">The items' type.</typeparam>
    void EnsureEach<TItem>(Func<T, IEnumerable<TItem>?> items, Action<IValidationBuilder<TItem>> rules);

    /// <summary>
    ///     Declares rules that apply only when a condition holds.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="rules">The rules.</param>
    void When(Func<T, bool> condition, Action<IValidationBuilder<T>> rules);

    /// <summary>
    ///     Declares rules that apply only when a condition does not hold.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="rules">The rules.</param>
    void Unless(Func<T, bool> condition, Action<IValidationBuilder<T>> rules);

    /// <summary>
    ///     Applies the rules of another type to the members <typeparamref name="T" /> shares with it by name and type.
    /// </summary>
    /// <typeparam name="TOther">The type whose rules to apply.</typeparam>
    void Include<TOther>();
}
