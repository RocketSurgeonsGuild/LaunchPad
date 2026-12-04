namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     Validates a <typeparamref name="T" />. The generator writes one for every type that has rules; it is what an application injects and calls.
/// </summary>
/// <remarks>
///     Validation is asynchronous, as a rule may wait (<c>MustAsync</c>). The validator of a type none of whose rules waits answers at
///     once, with a completed <see cref="ValueTask{TResult}" />.
/// </remarks>
/// <typeparam name="T">The type validated.</typeparam>
[PublicAPI]
public interface IValidator<in T>
{
    /// <summary>
    ///     Validates a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="cancellationToken">A token that cancels the rules that wait.</param>
    /// <returns>The rules the value did not meet.</returns>
    ValueTask<ValidationResult> ValidateAsync(T value, CancellationToken cancellationToken = default);
}
