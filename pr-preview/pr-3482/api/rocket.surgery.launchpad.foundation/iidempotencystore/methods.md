# IIdempotencyStore Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3482/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotencyStore](/LaunchPad/pr-preview/pr-3482/api/rocket.surgery.launchpad.foundation/iidempotencystore.md)
- Kind: `Methods`
- Members: `4`

Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as its own data, and it replaces the default.

<a id="getasync"></a>
<a id="getasync-string-cancellationtoken"></a>

## GetAsync(string, CancellationToken)

- Name: `GetAsync(string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask<ReadOnlyMemory<byte>>`

The entry stored for a key, or null when there is none.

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

<a id="removeasync"></a>
<a id="removeasync-string-cancellationtoken"></a>

## RemoveAsync(string, CancellationToken)

- Name: `RemoveAsync(string, CancellationToken)`
- Modifiers: `abstract`
- Returns: `ValueTask`

Removes the entry of a key, if it has one.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask RemoveAsync(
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
- Modifiers: `abstract`
- Returns: `ValueTask`

Stores the entry of a key, for as long as `expiration` says.

```csharp
public interface IIdempotencyStore
{
    public abstract ValueTask SetAsync(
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
  How long to keep it: [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3482/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask` -- A task that completes when the entry is stored.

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
  How long to keep it: [IdempotencyOptions.Expiration](/LaunchPad/pr-preview/pr-3482/api/rocket.surgery.launchpad.foundation/idempotencyoptions/properties.md#expiration).
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<bool>` -- Whether the entry was stored: false when the key already had one.
