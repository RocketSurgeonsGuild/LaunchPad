# HybridCacheIdempotencyStore

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1655`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.3082c7062c1bd79b5c4ccd6ef5d5cfc49a5e190d/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs)
- Implements: [IIdempotencyStore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore.md)

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed class HybridCacheIdempotencyStore
    : Rocket.Surgery.LaunchPad.Foundation.IIdempotencyStore
{
    // ...
}
```

## Remarks

A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it.

## Constructors

- [HybridCacheIdempotencyStore(HybridCache)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/constructors.md#constructor-hybridcache) -- The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

## Methods

- [GetAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#getasync-string-cancellationtoken) : `ValueTask<ReadOnlyMemory<byte>>` -- The entry stored for a key, or null when there is none.
- [RemoveAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#removeasync-string-cancellationtoken) : `ValueTask` -- Removes the entry of a key, if it has one.
- [SetAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#setasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask` -- Stores the entry of a key, for as long as `expiration` says.
- [TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` -- Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.
