using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Polly;

namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

/// <summary>
///     A joint that adds the standard resilience handler to every <see cref="HttpClient" /> the application creates. It retries only requests
///     whose method is safe to send twice, unless <see cref="LaunchPadHttpClientOptions" /> says otherwise.
/// </summary>
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class StandardResilienceJoint : IServiceJoint
{
    // Set on a request by the client that sends it, as the handler and its options are the same for every client.
    private static readonly HttpRequestOptionsKey<bool> _retryUnsafeMethods = new("Rocket.Surgery.LaunchPad.RetryUnsafeMethods");

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.ConfigureHttpClientDefaults(http => http.AddStandardResilienceHandler().Configure(RetrySafeMethodsOnly));
        services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(LetClientRetryUnsafeMethods));
    }

    private static void RetrySafeMethodsOnly(HttpStandardResilienceOptions options)
    {
        var shouldHandle = options.Retry.ShouldHandle;
        options.Retry.ShouldHandle = arguments => MayRetry(arguments.Context.GetRequestMessage()) ? shouldHandle(arguments) : ValueTask.FromResult(false);
    }

    private static bool MayRetry(HttpRequestMessage? request) =>
        request is { }
     && ( request.Method == HttpMethod.Get
       || request.Method == HttpMethod.Head
       || request.Method == HttpMethod.Options
       || request.Method == HttpMethod.Trace
       || request.Method == HttpMethod.Query
       || ( request.Options.TryGetValue(_retryUnsafeMethods, out var retry) && retry ) );

    // The first handler of the client, so that it runs before the resilience handler.
    private static void LetClientRetryUnsafeMethods(HttpMessageHandlerBuilder builder)
    {
        if (builder.Services.GetRequiredService<IOptions<LaunchPadHttpClientOptions>>().Value.RetriesUnsafeMethods(builder.Name))
            builder.AdditionalHandlers.Insert(0, new RetryUnsafeMethodsHandler());
    }

    private sealed class RetryUnsafeMethodsHandler : DelegatingHandler
    {
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Options.Set(_retryUnsafeMethods, true);
            return base.Send(request, cancellationToken);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Options.Set(_retryUnsafeMethods, true);
            return base.SendAsync(request, cancellationToken);
        }
    }
}
