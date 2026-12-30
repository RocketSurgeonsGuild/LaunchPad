# HybridCacheIdempotencyStore Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [HybridCacheIdempotencyStore](/LaunchPad/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore.md)
- Kind: `Constructors`
- Members: `1`

The default [IIdempotencyStore](/LaunchPad/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

<a id="constructor"></a>
<a id="constructor-hybridcache"></a>

## HybridCacheIdempotencyStore(HybridCache)

- Name: `Constructor(HybridCache)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.815fef873c4f68899b4205ff00f54c87f070fb68/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L14)

The default [IIdempotencyStore](/LaunchPad/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public HybridCacheIdempotencyStore(
        HybridCache cache)
    {
        // ...
    }
}
```

## Parameters

- `cache` (`HybridCache`)
  The cache.

## Remarks

A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it.
