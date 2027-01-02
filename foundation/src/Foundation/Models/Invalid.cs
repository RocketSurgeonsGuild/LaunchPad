namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>The request is malformed or can never succeed as sent. HTTP 400, gRPC <c>InvalidArgument</c>, GraphQL <c>BAD_USER_INPUT</c>.</summary>
/// <param name="Detail">A human-readable explanation specific to this occurrence of the problem.</param>
[PublicAPI]
public sealed record Invalid(string? Detail = null) : IProblemDetailsData
{
    /// <summary>A human-readable explanation specific to this occurrence of the problem.</summary>
    public string? Detail { get; init; } = Detail;

    /// <inheritdoc />
    public string? Title { get; init; }

    /// <inheritdoc />
    public string? Link { get; init; }

    /// <inheritdoc />
    public string? Instance { get; init; }

    /// <inheritdoc />
    public IDictionary<string, object?> Properties { get; init; } = new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>The errors, by the path of the member each is about: <c>Stages[2].Thrust</c>, or empty for the request as a whole.</summary>
    public IReadOnlyDictionary<string, ValidationError[]> Errors { get; init; } = new Dictionary<string, ValidationError[]>(StringComparer.Ordinal);
}
