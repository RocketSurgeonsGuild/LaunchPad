namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>The caller isn't authenticated. HTTP 401, gRPC <c>Unauthenticated</c>, GraphQL <c>UNAUTHENTICATED</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Unauthorized(string? Detail = null) : IProblemDetailsData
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
