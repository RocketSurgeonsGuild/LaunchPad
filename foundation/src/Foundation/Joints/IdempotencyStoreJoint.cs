using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

using ZiggyCreatures.Caching.Fusion;

namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

/// <summary>
///     Registers what the idempotency behavior asks for in every application (docs/adr/0016-idempotency-is-a-mediator-behavior.md): FusionCache,
///     the <see cref="FusionCacheIdempotencyStore" /> unless the application registered a store of its own, a scope that names no caller unless
///     something names one, the clock and logging.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class IdempotencyStoreJoint : IServiceJoint
{
    /// <summary>After the application's own joints, so that a FusionCache one of them configures is the application's.</summary>
    public int Priority => int.MaxValue;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(IdempotencyBehavior.NoScope);

        // The application's cache, which it configures by adding it again: the last one added is the one it gets.
        if (!services.Any(static service => !service.IsKeyedService && service.ServiceType == typeof(IFusionCache))) services.AddFusionCache();

        // A cache of its own for the entries, which are bytes already and must not get the application's serializer or default options. Nothing
        // is written again later: by then the entry may be another request's.
        services
           .AddFusionCache(FusionCacheIdempotencyStore.CacheName)
           .WithCacheKeyPrefix("launchpad-idempotency:")
           .WithOptions(static options => options.EnableAutoRecovery = false)
           // FusionCache names the key in what it logs, and a key is the caller's secret: the store says what matters itself.
           .WithoutLogger()
           .WithSerializer(new IdempotencyEntrySerializer())
           .TryWithRegisteredDistributedCache();
        services.TryAddSingleton<IIdempotencyStore>(static provider => new FusionCacheIdempotencyStore(
            provider.GetRequiredService<IFusionCacheProvider>().GetCache(FusionCacheIdempotencyStore.CacheName),
            provider.GetRequiredService<ILogger<FusionCacheIdempotencyStore>>()
        ));
    }
}
