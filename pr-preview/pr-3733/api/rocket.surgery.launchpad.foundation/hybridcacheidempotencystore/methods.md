# HybridCacheIdempotencyStore Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation.md)
- Type: [HybridCacheIdempotencyStore](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore.md)
- Kind: `Methods`
- Members: `4`

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the entries of the idempotency behavior in HybridCache, a response for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) and a key in use for [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

<a id="getasync"></a>
<a id="getasync-string-cancellationtoken"></a>

## GetAsync(string, CancellationToken)

- Name: `GetAsync(string, CancellationToken)`
- Returns: `ValueTask<ReadOnlyMemory<byte>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L57-L60)

The entry stored for a key, or null when there is none or its time is over.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask<ReadOnlyMemory<byte>?> GetAsync(
        string key,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `key` (`string`)
  The key: the operation's name, then the caller's scope when there is one, then the key the caller sent.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ReadOnlyMemory<byte>>` -- The entry, or null.

<a id="tryaddasync"></a>
<a id="tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken"></a>

## TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)

- Name: `TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)`
- Returns: `ValueTask<bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L66-L76)

Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask<bool> TryAddAsync(
        string key,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `key` (`string`)
  The key, the operation's name in front of the caller's.
- `entry` (`ReadOnlyMemory<byte>`)
  The entry.
- `expiration` (`TimeSpan`)
  How long to keep it: [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration) for a request that begins, [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) for a response.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was stored: false when the key already had one whose time isn't over.

## Remarks

Across processes two requests can still both begin: HybridCache has no way to add an entry only where there is none.

<a id="tryremoveasync"></a>
<a id="tryremoveasync-string-readonlymemory-byte-cancellationtoken"></a>

## TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)

- Name: `TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)`
- Returns: `ValueTask<bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L101-L106)

Removes the entry of a key only while it is still the one given: another one is that of the same request sent again.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask<bool> TryRemoveAsync(
        string key,
        ReadOnlyMemory<byte> current,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `key` (`string`)
  The key, the operation's name in front of the caller's.
- `current` (`ReadOnlyMemory<byte>`)
  The entry to remove: another one is left alone.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was removed: false when the key has another one by now, or none.

## Remarks

Across processes the entry can still be another one by the time it is removed, when it is replaced at the same moment.

<a id="tryreplaceasync"></a>
<a id="tryreplaceasync-string-readonlymemory-byte-readonlymemory-byte-timespan-cancellationtoken"></a>

## TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)

- Name: `TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)`
- Returns: `ValueTask<bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3733-merge.Sha.4f0eaa66c62caec7c5274d4e94aa0d04483eabd3/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L89-L95)

Replaces the entry of a key only while it is still the one given, so of two requests that find the same entry they can't read, one runs, and the response of one never takes the place of another's.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `key` (`string`)
  The key, the operation's name in front of the caller's.
- `current` (`ReadOnlyMemory<byte>`)
  The entry to replace: another one is left alone.
- `entry` (`ReadOnlyMemory<byte>`)
  The entry to put in its place.
- `expiration` (`TimeSpan`)
  How long to keep it, from now on, as for [IIdempotencyStore.TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3733/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was replaced: false when the key has another one by now, or none.

## Exceptions

- `InvalidOperationException` -- The entry is larger than the cache allows. What was stored for the key stays.

## Remarks

Across processes two requests can still both replace it, when they do so at the same moment.
