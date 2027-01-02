namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     The rules of one member of <typeparamref name="T" />, in the order they are declared. The built-in rules are extension methods
///     (<see cref="Rules.MemberRulesExtensions" />), and an application adds its own with <see cref="Rules.ValidationRuleAttribute" />.
/// </summary>
/// <typeparam name="T">The type the rules are for.</typeparam>
/// <typeparam name="TMember">The member's type. A rule declared for a type applies to the members of every type that converts to it.</typeparam>
[PublicAPI]
public interface IMemberRules<T, out TMember>
{
    /// <summary>
    ///     A rule of the application's own, over the member's value.
    /// </summary>
    /// <param name="predicate">What must hold: a lambda or a method.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> Must(Func<TMember, bool> predicate);

    /// <summary>
    ///     A rule of the application's own, over the whole value and the member's value.
    /// </summary>
    /// <param name="predicate">What must hold: a lambda or a method.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> Must(Func<T, TMember, bool> predicate);

    /// <summary>
    ///     An asynchronous rule of the application's own, over the member's value. A type with one is validated asynchronously only.
    /// </summary>
    /// <param name="predicate">What must hold: a lambda or a method.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> MustAsync(Func<TMember, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>
    ///     An asynchronous rule of the application's own, over the whole value and the member's value.
    /// </summary>
    /// <param name="predicate">What must hold: a lambda or a method.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> MustAsync(Func<T, TMember, CancellationToken, ValueTask<bool>> predicate);

    /// <summary>
    ///     The rules declared so far for the member apply only when a condition holds.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> When(Func<T, bool> condition);

    /// <summary>
    ///     The rules declared so far for the member apply only when a condition does not hold.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> Unless(Func<T, bool> condition);

    /// <summary>
    ///     The message of the rule before, with <c>{Name}</c>, <c>{Value}</c> and the rule's own placeholders.
    /// </summary>
    /// <param name="template">The message template, a constant.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> WithMessage(string template);

    /// <summary>
    ///     The code of the rule before.
    /// </summary>
    /// <param name="code">The code, a constant.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> WithCode(string code);

    /// <summary>
    ///     The severity of the rule before.
    /// </summary>
    /// <param name="severity">The severity, a constant.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> WithSeverity(ValidationSeverity severity);

    /// <summary>
    ///     What the messages of the member's rules call it, in place of its name.
    /// </summary>
    /// <param name="name">The name, a constant.</param>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> WithName(string name);

    /// <summary>
    ///     The member's rules stop at the first one that fails.
    /// </summary>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> StopOnFailure();

    /// <summary>
    ///     Validates the member with the validator of its own type, and puts its failures under the member.
    /// </summary>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> ValidateNested();

    /// <summary>
    ///     Validates the member with a validator named here.
    /// </summary>
    /// <typeparam name="TValidator">The validator.</typeparam>
    /// <returns>The rules of the member.</returns>
    IMemberRules<T, TMember> ValidateWith<TValidator>()
        where TValidator : IValidator<TMember>;
}
