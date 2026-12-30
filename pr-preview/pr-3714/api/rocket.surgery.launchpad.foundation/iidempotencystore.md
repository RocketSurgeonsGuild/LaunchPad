# IIdempotencyStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1585`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/foundation/src/Foundation/IIdempotencyStore.cs)

Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as its own data, and it replaces the default.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IIdempotencyStore
{
    // ...
}
```

## Remarks

The behavior adds an entry with [IIdempotencyStore.TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) when a request with a new key begins, which marks the key in use, replaces it with [IIdempotencyStore.SetAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#setasync-string-readonlymemory-byte-timespan-cancellationtoken) when the request is answered, and removes it with [IIdempotencyStore.RemoveAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#removeasync-string-cancellationtoken) when the handler throws or refuses the caller, so a retry runs. The entries are opaque: the behavior writes them through the application's JSON options and reads them back the same way. The key already names the operation and the caller ( [IIdempotencyScope](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md)), so the keys of two operations, or of two callers, never collide.

## Methods

- [GetAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#getasync-string-cancellationtoken) : `ValueTask<ReadOnlyMemory<byte>>` `abstract` -- The entry stored for a key, or null when there is none.
- [RemoveAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#removeasync-string-cancellationtoken) : `ValueTask` `abstract` -- Removes the entry of a key, if it has one.
- [SetAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#setasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask` `abstract` -- Stores the entry of a key, for as long as `expiration` says.
- [TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` `abstract` -- Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.
