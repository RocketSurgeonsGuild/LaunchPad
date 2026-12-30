# HybridCacheIdempotencyStore Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation.md)
- Type: [HybridCacheIdempotencyStore](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore.md)
- Kind: `Constructors`
- Members: `1`

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

<a id="constructor"></a>
<a id="constructor-hybridcache"></a>

## HybridCacheIdempotencyStore(HybridCache)

- Name: `Constructor(HybridCache)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3764-merge.Sha.a89de20903265a682d81685e495d8e0938230196/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L14)

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3764/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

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
