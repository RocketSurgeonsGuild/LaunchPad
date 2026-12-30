# IIdempotencyStore Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotencyStore](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/iidempotencystore.md)
- Kind: `Methods`
- Members: `4`

Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as its own data, and it replaces the default.

<a id="getasync"></a>
<a id="getasync-string-cancellationtoken"></a>

## GetAsync(string, CancellationToken)

- Name: `GetAsync(string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ReadOnlyMemory<byte>>`

The entry stored for a key, or null when there is none or its time is over.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask<ReadOnlyMemory<byte>?> GetAsync(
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
- Modifiers: `abstract`
- Returns: `ValueTask<bool>`

Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask<bool> TryAddAsync(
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
  How long to keep it: [IdempotencyOptions.InUseExpiration](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#inuseexpiration) for a request that begins, [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration) for a response.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was stored: false when the key already had one whose time isn't over.

<a id="tryremoveasync"></a>
<a id="tryremoveasync-string-readonlymemory-byte-cancellationtoken"></a>

## TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)

- Name: `TryRemoveAsync(string, ReadOnlyMemory<byte>, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<bool>`

Removes the entry of a key only while it is still the one given: another one is that of the same request sent again.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask<bool> TryRemoveAsync(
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

<a id="tryreplaceasync"></a>
<a id="tryreplaceasync-string-readonlymemory-byte-readonlymemory-byte-timespan-cancellationtoken"></a>

## TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)

- Name: `TryReplaceAsync(string, ReadOnlyMemory<byte>, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<bool>`

Replaces the entry of a key only while it is still the one given, so of two requests that find the same entry they can't read, one runs, and the response of one never takes the place of another's.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask<bool> TryReplaceAsync(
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
  How long to keep it, from now on, as for [IIdempotencyStore.TryAddAsync(string, ReadOnlyMemory<byte>, TimeSpan, CancellationToken)](/LaunchPad/pr-preview/pr-3785/api/rocket.surgery.launchpad.foundation/iidempotencystore/methods.md#tryaddasync-string-readonlymemory-byte-timespan-cancellationtoken).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was replaced: false when the key has another one by now, or none.
