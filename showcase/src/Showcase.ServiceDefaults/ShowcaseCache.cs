using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

using StackExchange.Redis;

using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;

namespace Showcase.ServiceDefaults;

/// <summary>The cache of a service: FusionCache, in memory first and then in the Valkey the AppHost runs.</summary>
public static class ShowcaseCache
{
    /// <summary>The name of the Valkey resource in the AppHost, and so of the connection string each service gets.</summary>
    public const string ConnectionName = "cache";

    /// <summary>
    ///     Adds FusionCache with Valkey behind it. What one instance of a service puts there the others read, and the backplane tells them when
    ///     an entry is removed, so none keeps an old one in its memory.
    /// </summary>
    /// <param name="builder">The application.</param>
    /// <param name="types">
    ///     The JSON metadata of what the service caches: each cached type T as <c>FusionCacheDistributedEntry&lt;T&gt;</c> in a JSON context. Nothing
    ///     here is serialized through reflection.
    /// </param>
    public static IFusionCacheBuilder AddShowcaseCache(this IHostApplicationBuilder builder, IJsonTypeInfoResolver types)
    {
        // Aspire's integration: one IConnectionMultiplexer with a health check and traces, and an IDistributedCache on it. HybridCache, which
        // keeps LaunchPad's idempotency keys, finds the same IDistributedCache by itself.
        builder.AddRedisDistributedCache(ConnectionName);

        builder.Services
               .AddOpenTelemetry()
               .WithTracing(tracing => tracing.AddFusionCacheInstrumentation())
               .WithMetrics(metrics => metrics.AddFusionCacheInstrumentation());

        return builder.Services
                      .AddFusionCache()
                      .WithDefaultEntryOptions(
                           options =>
                           {
                               options.Duration = TimeSpan.FromSeconds(10);
                               // When what fills an entry fails, the last value is good for a while longer.
                               options.IsFailSafeEnabled = true;
                               options.FailSafeMaxDuration = TimeSpan.FromMinutes(5);
                               options.FailSafeThrottleDuration = TimeSpan.FromSeconds(5);
                               // A Valkey that is slow or away doesn't hold a request up: memory answers.
                               options.DistributedCacheSoftTimeout = TimeSpan.FromMilliseconds(500);
                               options.DistributedCacheHardTimeout = TimeSpan.FromSeconds(2);
                               options.AllowBackgroundDistributedCacheOperations = true;
                           }
                       )
                      .WithSerializer(new FusionCacheSystemTextJsonSerializer(new JsonSerializerOptions { TypeInfoResolver = types }))
                      .WithRegisteredDistributedCache()
                      .WithBackplane(
                           static services => new RedisBackplane(
                               new RedisBackplaneOptions
                               {
                                   // The connection Aspire made, and not a second one.
                                   ConnectionMultiplexerFactory = () => Task.FromResult(services.GetRequiredService<IConnectionMultiplexer>()),
                               }
                           )
                       );
    }
}
