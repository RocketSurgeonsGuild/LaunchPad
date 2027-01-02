namespace Rocket.Surgery.LaunchPad.Foundation;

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
public sealed record PreconditionFailed(string? Detail = null) : IProblemDetailsData
{

    /// <inheritdoc />
    public string? Detail { get; init; } = Detail;

    /// <inheritdoc />
    public string? Title { get; init; }

    /// <inheritdoc />
    public string? Link { get; init; }

    /// <inheritdoc />
    public string? Instance { get; init; }

    /// <inheritdoc />
    public IDictionary<string, object?> Properties { get; init; } = new Dictionary<string, object?>(StringComparer.Ordinal);
}
