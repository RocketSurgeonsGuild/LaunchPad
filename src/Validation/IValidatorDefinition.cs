namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     A class that declares rules for <typeparamref name="T" />. Its dependencies are its constructor's parameters, and its
///     <see cref="Validate" /> is read by the generator at build time and never called: the rules it declares are written into the generated
///     <see cref="IValidator{T}" /> of <typeparamref name="T" />, with every other rule the type has.
/// </summary>
/// <remarks>
///     The class must be <see langword="partial" />. A function does the same with less: a <see langword="static" /> method named
///     <c>Validate</c> whose first parameter is an <see cref="IValidationBuilder{T}" /> and whose other parameters are its dependencies.
/// </remarks>
/// <typeparam name="T">The type the rules are for: a type to validate, or a base class or interface whose rules apply to everything under it.</typeparam>
[PublicAPI]
public interface IValidatorDefinition<T>
{
    /// <summary>
    ///     Declares the rules. The body may only call the builder.
    /// </summary>
    /// <param name="v">The builder.</param>
    void Validate(IValidationBuilder<T> v);
}
