# IdempotentResponse Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotentResponse](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)
- Kind: `Methods`
- Members: `4`

A stored response: the name of its case and the case's value, written and read through the metadata of the application's JSON options, never by reflection. The `Foundation.IIdempotentRequest`2` s LaunchPad's analyzer writes use it.

<a id="open"></a>
<a id="open-readonlymemory-byte"></a>

## Open(ReadOnlyMemory<byte>)

- Name: `Open(ReadOnlyMemory<byte>)`
- Modifiers: `static`
- Returns: [IdempotentResponse](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L71-L84)

Opens a stored entry.

```csharp
public struct IdempotentResponse
{
    public static IdempotentResponse Open(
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

[IdempotentResponse](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse.md) -- The response; its [IdempotentResponse.Case](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/properties.md#case) is null when the entry is not one.

<a id="read"></a>
<a id="read-jsonserializeroptions"></a>

## Read(JsonSerializerOptions)

- Name: `Read(JsonSerializerOptions)`
- Returns: `T`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L92-L93)

Reads the case's value.

```csharp
public struct IdempotentResponse
{
    public T Read<T>(
        JsonSerializerOptions options)
    {
        // ...
    }
}
```

## Parameters

- `options` (`JsonSerializerOptions`)
  The application's JSON options, whose metadata reads the value.

## Returns

`T` -- The value.

<a id="write"></a>
<a id="write-string-t-jsonserializeroptions"></a>

## Write(string, T, JsonSerializerOptions)

- Name: `Write(string, T, JsonSerializerOptions)`
- Modifiers: `static`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L33-L44)

Writes a response of a case.

```csharp
public struct IdempotentResponse
{
    public static byte[] Write<T>(
        string @case,
        T value,
        JsonSerializerOptions options)
    {
        // ...
    }
}
```

## Parameters

- `case` (`string`)
  The name of the case.
- `value` (`T`)
  The case's value.
- `options` (`JsonSerializerOptions`)
  The application's JSON options, whose metadata writes the value.

## Returns

`byte[]` -- The entry.

<a id="write-string"></a>

## Write(string)

- Name: `Write(string)`
- Modifiers: `static`
- Returns: `byte[]`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L52-L61)

Writes a response of a case that has no value: the mediator's unit, or a null response.

```csharp
public struct IdempotentResponse
{
    public static byte[] Write(
        string @case)
    {
        // ...
    }
}
```

## Parameters

- `case` (`string`)
  The name of the case.

## Returns

`byte[]` -- The entry.
