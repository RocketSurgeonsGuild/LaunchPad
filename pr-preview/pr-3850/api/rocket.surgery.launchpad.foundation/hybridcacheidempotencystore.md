# HybridCacheIdempotencyStore

- Kind: `class`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1591`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3850-merge.Sha.07789743f04cfd515f412c3a8b5ebdeaf2e0efbb/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs)
- Implements: [IIdempotencyStore](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/iidempotencystore.md)

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the entries of the idempotency behavior in HybridCache, a response for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) and a key in use for [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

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

A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it, as a singleton: of two requests with one key, an instance of it lets one begin.

## Constructors

- [HybridCacheIdempotencyStore(HybridCache, IDistributedCache?, ILogger<HybridCacheIdempotencyStore>, long?)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/constructors.md#constructor-hybridcache-idistributedcache-ilogger-hybridcacheidempotencystore-long) -- The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the entries of the idempotency behavior in HybridCache, a response for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) and a key in use for [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

## Methods

- [GetAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#getasync-string-cancellationtoken) : `ValueTask<ReadOnlyMemory<byte>>` -- The entry stored for a key, or null when there is none or its time is over.
- [TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` -- Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.
- [TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#tryremoveasync-string-readonlymemory-byte-cancellationtoken) : `ValueTask<bool>` -- Removes the entry of a key only while it is still the one given: another one is that of the same request sent again.
- [TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3850/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore/methods.md#tryreplaceasync-string-readonlymemory-byte-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` -- Replaces the entry of a key only while it is still the one given, so of two requests that find the same entry they can't read, one runs, and the response of one never takes the place of another's.
