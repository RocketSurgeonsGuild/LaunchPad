using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Says what LaunchPad's resilience handler does for one client.
/// </summary>
[PublicAPI]
public static class LaunchPadHttpClientBuilderExtensions
{
    /// <summary>
    ///     Has this client retry a request whatever its method, POST included, or not. Use it where the server handles a repeated request
    ///     once, for example by an idempotency key.
    /// </summary>
    /// <param name="builder">The client. In <c>ConfigureHttpClientDefaults</c> it is every client.</param>
    /// <param name="retry">Whether it does.</param>
    /// <returns>The client.</returns>
    public static IHttpClientBuilder RetryUnsafeMethods(this IHttpClientBuilder builder, bool retry = true)
    {
        ArgumentNullException.ThrowIfNull(builder);
        // the builder of the defaults has no name
        var name = builder.Name;
        builder.Services.Configure<LaunchPadHttpClientOptions>(
            options =>
            {
                if (name is null) options.RetryUnsafeMethods = retry;
                else options.Clients[name] = retry;
            }
        );
        return builder;
    }
}
