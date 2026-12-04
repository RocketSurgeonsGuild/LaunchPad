namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Validates a <typeparamref name="T" />. The generator writes one for every type that has rules; it is what an application injects and calls.
/// </summary>
/// <remarks>
///     Every validated type has one. A type whose rules are all synchronous has an <see cref="IValidate{T}" /> as well.
/// </remarks>
/// <typeparam name="T">The type validated.</typeparam>
[PublicAPI]
public interface IValidateAsync<in T>
{
    /// <summary>
    ///     Validates a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="cancellationToken">A token that cancels the rules that wait.</param>
    /// <returns>The rules the value did not meet.</returns>
    ValueTask<ValidationResult> ValidateAsync(T value, CancellationToken cancellationToken = default);
}

/// <summary>
///     Validates a <typeparamref name="T" /> synchronously. Only a type with no asynchronous rule has one: asking for the
///     <see cref="IValidate{T}" /> of a type that has an asynchronous rule is a build error.
/// </summary>
/// <typeparam name="T">The type validated.</typeparam>
[PublicAPI]
public interface IValidate<in T> : IValidateAsync<T>
{
    /// <summary>
    ///     Validates a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The rules the value did not meet.</returns>
    ValidationResult Validate(T value);

    /// <inheritdoc />
    ValueTask<ValidationResult> IValidateAsync<T>.ValidateAsync(T value, CancellationToken cancellationToken) => new(Validate(value));
}
