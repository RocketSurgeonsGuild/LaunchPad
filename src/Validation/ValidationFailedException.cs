namespace Rocket.Surgery.LaunchPad.Validation;

/// <summary>
///     A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem
///     details over HTTP, <c>InvalidArgument</c> over gRPC, one error for each failure in GraphQL.
/// </summary>
[PublicAPI]
public sealed class ValidationFailedException : Exception
{
    /// <summary>
    ///     Creates the exception with no result.
    /// </summary>
    public ValidationFailedException() : this(ValidationResult.Valid) { }

    /// <summary>
    ///     Creates the exception with a message and no result.
    /// </summary>
    /// <param name="message">The message.</param>
    public ValidationFailedException(string message) : base(message) { }

    /// <summary>
    ///     Creates the exception with a message and no result.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">What caused it.</param>
    public ValidationFailedException(string message, Exception innerException) : base(message, innerException) { }

    /// <summary>
    ///     Creates the exception for a result that has errors.
    /// </summary>
    /// <param name="result">The result of the validation.</param>
    public ValidationFailedException(ValidationResult result) : base(Describe(result)) => Result = result;

    /// <summary>
    ///     The result of the validation: its errors, and the warnings and information that came with them.
    /// </summary>
    public ValidationResult Result { get; }

    private static string Describe(ValidationResult result)
    {
        var messages = new List<string>();
        foreach (var failure in result.Errors)
        {
            messages.Add(failure.Path.Length == 0 ? failure.Message : failure.Path + ": " + failure.Message);
        }

        return messages.Count == 0 ? "Validation failed." : "Validation failed: " + string.Join("; ", messages);
    }
}
