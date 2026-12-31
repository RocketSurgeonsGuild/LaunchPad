namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     What the resilience handler LaunchPad adds to every <see cref="HttpClient" /> of the client factory retries
///     (<see cref="Joints.StandardResilienceJoint" />).
/// </summary>
/// <remarks>
///     It retries GET, HEAD, OPTIONS, TRACE and QUERY, which are safe to send twice. A request with any other method is sent once: one that
///     timed out may have been handled. The handler's timeouts, rate limiter and circuit breaker are the same for every method.
/// </remarks>
[PublicAPI]
public sealed class LaunchPadHttpClientOptions
{
    /// <summary>
    ///     Whether every client retries a request whatever its method. The default is <see langword="false" />.
    /// </summary>
    public bool RetryUnsafeMethods { get; set; }

    /// <summary>
    ///     The clients that don't do as <see cref="RetryUnsafeMethods" /> says, by name: whether each retries a request whatever its method.
    ///     <see cref="LaunchPadHttpClientBuilderExtensions.RetryUnsafeMethods" /> adds a client.
    /// </summary>
    public IDictionary<string, bool> Clients { get; } = new Dictionary<string, bool>(StringComparer.Ordinal);

    internal bool RetriesUnsafeMethods(string? client) => client is { } && Clients.TryGetValue(client, out var retry) ? retry : RetryUnsafeMethods;
}
