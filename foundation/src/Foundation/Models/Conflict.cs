namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>The request conflicts with the current state. HTTP 409, gRPC <c>FailedPrecondition</c>, GraphQL <c>CONFLICT</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Conflict(string? Detail = null) : IProblemDetailsData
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
