# HybridCacheIdempotencyStore Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Type: [HybridCacheIdempotencyStore](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore.md)
- Kind: `Constructors`
- Members: `1`

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the entries of the idempotency behavior in HybridCache, a response for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) and a key in use for [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

<a id="constructor"></a>
<a id="constructor-hybridcache-idistributedcache-ilogger-hybridcacheidempotencystore-long"></a>

## HybridCacheIdempotencyStore(HybridCache, IDistributedCache?, ILogger<HybridCacheIdempotencyStore>, long?)

- Name: `Constructor(HybridCache, IDistributedCache?, ILogger<HybridCacheIdempotencyStore>, long?)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.a2b2887b72623cf1d6a00ee8bb4802d94245bfda/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L30-L52)

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the entries of the idempotency behavior in HybridCache, a response for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) and a key in use for [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public HybridCacheIdempotencyStore(
        HybridCache cache,
        IDistributedCache? distributed = null,
        ILogger<HybridCacheIdempotencyStore>? logger = null,
        long? maximumPayloadBytes = null)
    {
        // ...
    }
}
```

## Parameters

- `cache` (`HybridCache`)
  The cache.
- `distributed` (`IDistributedCache?`) `optional`
  The distributed cache behind it, if there is one, whose entries count before those in memory. HybridCache doesn't say that it could not read it, so the store asks it too when a key is new.
- `logger` (`ILogger<HybridCacheIdempotencyStore>`) `optional`
  Where to say so.
- `maximumPayloadBytes` (`long?`) `optional`
  How large an entry the cache takes, `HybridCacheOptions.MaximumPayloadBytes`: HybridCache doesn't say either that it left out one that is larger.

## Remarks

A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it, as a singleton: of two requests with one key, an instance of it lets one begin.
