# HybridCacheIdempotencyStore Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.md)
- Type: [HybridCacheIdempotencyStore](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/hybridcacheidempotencystore.md)
- Kind: `Methods`
- Members: `4`

The default [IIdempotencyStore](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/iidempotencystore.md): keeps the responses the idempotency behavior stores in HybridCache, for [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration). An entry can be evicted, or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its own store, which replaces this one.

<a id="getasync"></a>
<a id="getasync-string-cancellationtoken"></a>

## GetAsync(string, CancellationToken)

- Name: `GetAsync(string, CancellationToken)`
- Returns: `ValueTask<ReadOnlyMemory<byte>>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L25-L30)

The entry stored for a key, or null when there is none.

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

<a id="removeasync"></a>
<a id="removeasync-string-cancellationtoken"></a>

## RemoveAsync(string, CancellationToken)

- Name: `RemoveAsync(string, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L67)

Removes the entry of a key, if it has one.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask RemoveAsync(
        string key,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `key` (`string`)
  The key, the operation's name in front of the caller's.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the entry is removed.

<a id="setasync"></a>
<a id="setasync-string-readonlymemory-byte-timespan-cancellationtoken"></a>

## SetAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)

- Name: `SetAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)`
- Returns: `ValueTask`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L34)

Stores the entry of a key, for as long as `expiration` says.

```csharp
public sealed class HybridCacheIdempotencyStore
{
    public ValueTask SetAsync(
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
  The key: the operation's name, then the caller's scope when there is one, then the key the caller sent.
- `entry` (`ReadOnlyMemory<byte>`)
  The entry.
- `expiration` (`TimeSpan`)
  How long to keep it: [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the entry is stored.

<a id="tryaddasync"></a>
<a id="tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken"></a>

## TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)

- Name: `TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)`
- Returns: `ValueTask<bool>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/HybridCacheIdempotencyStore.cs#L43-L64)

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
  How long to keep it: [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was stored: false when the key already had one.

## Remarks

HybridCache has no add-if-absent: the entry is created through GetOrCreateAsync, whose factory runs once for concurrent callers of a key in this process, and only when the cache has no entry. Across processes two requests can still both begin.
