namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The caller isn't signed in: what a stream or a request with no response throws where an operation that answers once returns its
///     <see cref="Unauthorized" /> case. HTTP 401, gRPC <c>Unauthenticated</c>, GraphQL <c>UNAUTHENTICATED</c>.
/// </summary>
/// <remarks>A caller who is signed in and may not do this is a <see cref="NotAuthorizedException" />.</remarks>
/// <seealso cref="Exception" />
[PublicAPI]
public sealed class NotAuthenticatedException : ProblemDetailsException
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="NotAuthenticatedException" /> class.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public NotAuthenticatedException(string message) : base(message) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="NotAuthenticatedException" /> class.
    /// </summary>
    /// <param name="message">The error message that explains the reason for the exception.</param>
    /// <param name="innerException">
    ///     The exception that is the cause of the current exception, or a null reference (Nothing in Visual Basic) if no inner exception is
    ///     specified.
    /// </param>
    public NotAuthenticatedException(string message, Exception innerException) : base(message, innerException) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="NotAuthenticatedException" /> class.
    /// </summary>
    public NotAuthenticatedException() : base("Not Authenticated") { }
}
