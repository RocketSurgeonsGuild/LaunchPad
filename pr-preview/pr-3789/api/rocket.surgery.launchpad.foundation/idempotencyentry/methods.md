# IdempotencyEntry Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyEntry](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/idempotencyentry.md)
- Kind: `Methods`
- Members: `4`

What the idempotency behavior keeps in the [IIdempotencyStore](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/iidempotencystore.md) for a key: the hash of the request that first sent it, and either that the request is still running or the response it was answered with (an [IdempotentResponse](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)).

<a id="answered"></a>
<a id="answered-string-readonlymemory-byte"></a>

## Answered(string, ReadOnlyMemory<byte>)

- Name: `Answered(string, ReadOnlyMemory<byte>)`
- Modifiers: `static`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L39)

The entry of a key whose first request was answered.

```csharp
public struct IdempotencyEntry
{
    public static byte[] Answered(
        string hash,
        ReadOnlyMemory<byte> response)
    {
        // ...
    }
}
```

## Parameters

- `hash` (`string`)
  The request's hash.
- `response` (`ReadOnlyMemory<byte>`)
  The response, as `IIdempotentRequest`2.Write` wrote it.

## Returns

`byte[]` -- The entry.

<a id="hashof"></a>
<a id="hashof-t-string-jsonserializeroptions"></a>

## HashOf(T, string, JsonSerializerOptions)

- Name: `HashOf(T, string, JsonSerializerOptions)`
- Modifiers: `static`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L77-L101)

A hash of a request's JSON, written through the application's JSON options, without the property of its key: SHA-256 of the remaining JSON, as base 64.

```csharp
public struct IdempotencyEntry
{
    public static string HashOf<T>(
        T request,
        string keyProperty,
        JsonSerializerOptions options)
    {
        // ...
    }
}
```

## Parameters

- `request` (`T`)
  The request.
- `keyProperty` (`string`)
  The JSON name of the request's `[IdempotencyKey]` member.
- `options` (`JsonSerializerOptions`)
  The application's JSON options, which must have the request's metadata.

## Returns

`string` -- The hash.

<a id="open"></a>
<a id="open-readonlymemory-byte"></a>

## Open(ReadOnlyMemory<byte>)

- Name: `Open(ReadOnlyMemory<byte>)`
- Modifiers: `static`
- Returns: [IdempotencyEntry](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/idempotencyentry.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L48-L64)

Opens a stored entry.

```csharp
public struct IdempotencyEntry
{
    public static IdempotencyEntry Open(
        ReadOnlyMemory<byte> entry)
    {
        // ...
    }
}
```

## Parameters

- `entry` (`ReadOnlyMemory<byte>`)
  The entry.

## Returns

[IdempotencyEntry](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/idempotencyentry.md) -- The entry; its [IdempotencyEntry.Hash](/LaunchPad/pr-preview/pr-3789/api/rocket.surgery.launchpad.foundation/idempotencyentry/properties.md#hash) is null when it is not one the behavior wrote.

<a id="running"></a>
<a id="running-string"></a>

## Running(string)

- Name: `Running(string)`
- Modifiers: `static`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3789-merge.Sha.1a8357423d761ab395d59438e3f3cccb201ed995/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L33)

The entry of a key whose request is still running. No two are the same, so that a request knows its own entry from that of the same request sent again.

```csharp
public struct IdempotencyEntry
{
    public static byte[] Running(
        string hash)
    {
        // ...
    }
}
```

## Parameters

- `hash` (`string`)
  The request's hash.

## Returns

`byte[]` -- The entry.
