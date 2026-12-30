namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The base of LaunchPad's standard error cases: what a handler returns, as a case of its result union, instead of throwing. Each transport
///     turns a case into its own error shape (HTTP ProblemDetails, a gRPC status, a GraphQL error) from <see cref="IProblemDetailsData" />.
/// </summary>
/// <remarks>
///     A union may list the derived cases it can return (<c>union GetRocketResult(RocketModel, NotFound)</c>), or <see cref="Problem" /> itself to
///     return any of them. See <c>docs/design/union-types.md</c>.
/// </remarks>
[PublicAPI]
public abstract record Problem : IProblemDetailsData
{
    /// <summary>Initializes a problem with an optional detail message.</summary>
    /// <param name="detail">A human-readable explanation specific to this occurrence of the problem.</param>
    protected Problem(string? detail = null) => Detail = detail;

    /// <summary>A human-readable explanation specific to this occurrence of the problem.</summary>
    public string? Detail { get; init; }

    /// <inheritdoc />
    public string? Title { get; init; }

    /// <inheritdoc />
    public string? Link { get; init; }

    /// <inheritdoc />
    public string? Instance { get; init; }

    /// <inheritdoc />
    public IDictionary<string, object?> Properties { get; init; } = new Dictionary<string, object?>(StringComparer.Ordinal);
}

/// <summary>
///     The value case of a union response that answers with nothing: <c>union DeleteRocketResult(NoContent, NotFound)</c>. HTTP 204, gRPC
///     <c>Empty</c>, GraphQL <c>true</c>.
/// </summary>
/// <remarks>An operation that cannot fail needs no union: its request is an <c>IRequest</c>, which has no response.</remarks>
[PublicAPI]
public readonly record struct NoContent
{
    /// <summary>The value.</summary>
    public static NoContent Value => default;
}

/// <summary>The requested entity doesn't exist. HTTP 404, gRPC <c>NotFound</c>, GraphQL <c>NOT_FOUND</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record NotFound(string? Detail = null) : Problem(Detail);

/// <summary>
///     One reason a request is not valid, as every transport tells its client: in the <c>Errors</c> of <see cref="Invalid" /> and
///     <see cref="UnprocessableEntity" />, by the path of the member it is about.
/// </summary>
/// <param name="Code">What is wrong, for a program: it stays the same whatever the message says. For a rule of a validator, the rule's code (<c>MaxLength</c>).</param>
/// <param name="Message">What is wrong, for a person.</param>
[PublicAPI]
public sealed record ValidationError(string Code, string Message)
{
    /// <summary>
    ///     The values of the message's placeholders as text, by name, for a client that writes the message itself. The value the client sent is not
    ///     among them, and one that is null is left out.
    /// </summary>
    public IReadOnlyDictionary<string, string> Arguments { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);
}

/// <summary>The request is malformed or can never succeed as sent. HTTP 400, gRPC <c>InvalidArgument</c>, GraphQL <c>BAD_USER_INPUT</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Invalid(string? Detail = null) : Problem(Detail)
{
    /// <summary>The errors, by the path of the member each is about: <c>Stages[2].Thrust</c>, or empty for the request as a whole.</summary>
    public IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new Dictionary<string, ValidationError[]>(StringComparer.Ordinal);
}

/// <summary>
///     The request is well formed but fails validation: what a validator reports. HTTP 422, gRPC <c>InvalidArgument</c>, GraphQL
///     <c>BAD_USER_INPUT</c>.
/// </summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record UnprocessableEntity(string? Detail = null) : Problem(Detail)
{
    /// <summary>The errors, by the path of the member each is about: <c>Stages[2].Thrust</c>, or empty for the request as a whole.</summary>
    public IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new Dictionary<string, ValidationError[]>(StringComparer.Ordinal);
}

/// <summary>The caller isn't authenticated. HTTP 401, gRPC <c>Unauthenticated</c>, GraphQL <c>UNAUTHENTICATED</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Unauthorized(string? Detail = null) : Problem(Detail);

/// <summary>The caller may not do this. HTTP 403, gRPC <c>PermissionDenied</c>, GraphQL <c>FORBIDDEN</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Forbidden(string? Detail = null) : Problem(Detail);

/// <summary>The request conflicts with the current state. HTTP 409, gRPC <c>FailedPrecondition</c>, GraphQL <c>CONFLICT</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Conflict(string? Detail = null) : Problem(Detail);

/// <summary>
///     The caller's copy is out of date: the version it sent (an <c>If-Match</c> entity tag) is no longer the current one, so the change wasn't
///     made. HTTP 412, gRPC <c>Aborted</c>, GraphQL <c>PRECONDITION_FAILED</c>.
/// </summary>
/// <remarks>
///     <see cref="Conflict" /> is for a request that can't be carried out against data the caller couldn't have known about (a name already
///     taken, a reference that is gone); this is for optimistic concurrency, where the caller loads the value again and retries.
/// </remarks>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record PreconditionFailed(string? Detail = null) : Problem(Detail);
