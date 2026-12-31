# IIdempotencyStore

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1891`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3826-merge.Sha.173bc91969bc1d5942057b51656ace6c13966b02/foundation/src/Foundation/IIdempotencyStore.cs)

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

The behavior adds an entry with [IIdempotencyStore.TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) when a request with a new key begins, which marks the key in use, replaces it with [IIdempotencyStore.TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryreplaceasync-string-readonlymemory-byte-readonlymemory-byte-timespan-cancellationtoken) when the request is answered, and removes it with [IIdempotencyStore.TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryremoveasync-string-readonlymemory-byte-cancellationtoken) when the handler throws or refuses the caller, so a retry runs. It replaces an entry it can't read, an earlier version's for example, the same way. No method changes an entry without a condition, since the same request sent again may have put its own there. That a handler runs once is up to them: a store where they are atomic for every instance of the application, as a unique key of a database and an update of the row with the entry that was read make them, keeps that promise across instances.

An entry counts until its expiration and not a moment longer, for every method, whether or not it is still there: a row that only a nightly job removes must not be found before that, or a key that a killed process left in use would stay so until the job runs. [IIdempotencyStore.TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) takes the place of such an entry.

The entries are opaque: the behavior writes them through the application's JSON options and reads them back the same way. The key already names the operation and the caller ( [IIdempotencyScope](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencyscope.md)), so the keys of two operations, or of two callers, never collide. It has 450 characters at most, none of which is a control character: a longer one is replaced by its hash.

## Methods

- [GetAsync(string, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#getasync-string-cancellationtoken) : `ValueTask<ReadOnlyMemory<byte>>` `abstract` -- The entry stored for a key, or null when there is none or its time is over.
- [TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` `abstract` -- Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.
- [TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryremoveasync-string-readonlymemory-byte-cancellationtoken) : `ValueTask<bool>` `abstract` -- Removes the entry of a key only while it is still the one given: another one is that of the same request sent again.
- [TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3826/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryreplaceasync-string-readonlymemory-byte-readonlymemory-byte-timespan-cancellationtoken) : `ValueTask<bool>` `abstract` -- Replaces the entry of a key only while it is still the one given, so of two requests that find the same entry they can't read, one runs, and the response of one never takes the place of another's.
