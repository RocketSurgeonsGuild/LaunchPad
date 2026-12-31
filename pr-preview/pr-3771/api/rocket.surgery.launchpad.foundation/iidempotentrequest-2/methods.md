# IIdempotentRequest<TRequest, TResponse> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation.md)
- Type: [IIdempotentRequest<TRequest, TResponse>](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2.md)
- Kind: `Methods`
- Members: `6`

What the idempotency behavior needs to know of a request with an `[IdempotencyKey]` member: its key, and how to store and read back its response. LaunchPad's analyzer writes and registers one for every such request, where the request is declared.

<a id="getkey"></a>
<a id="getkey-trequest"></a>

## GetKey(TRequest)

- Name: `GetKey(TRequest)`
- Modifiers: `abstract` `nullable`
- Returns: `string?`

The key the caller sent, or null when it sent none.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract string? IIdempotentRequest<TRequest, GetKey(TRequest request)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.

## Returns

`string?` -- The key.

<a id="hash"></a>
<a id="hash-trequest-jsonserializeroptions"></a>

## Hash(TRequest, JsonSerializerOptions)

- Name: `Hash(TRequest, JsonSerializerOptions)`
- Modifiers: `abstract`
- Returns: `string`

A hash of the request's JSON, written through the application's JSON options without the key member: a key sent again with a request whose hash differs was reused for a different request.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract string IIdempotentRequest<TRequest, Hash(TRequest request, JsonSerializerOptions options)
    {
        // ...
    }
}
```

## Parameters

- `request` (`TRequest`)
  The request.
- `options` (`JsonSerializerOptions`)
  The application's JSON options, which must have the request's metadata.

## Returns

`string` -- The hash, as base 64.

<a id="keyinuse"></a>
<a id="keyinuse-conflict"></a>

## KeyInUse(Conflict)

- Name: `KeyInUse(Conflict)`
- Modifiers: `abstract`
- Returns: `TResponse`

The response to a key whose first request is still running: the response's `Conflict` case, or its `Problem` case.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract TResponse IIdempotentRequest<TRequest, KeyInUse(Conflict problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` ([Conflict](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/conflict.md))
  The problem.

## Returns

`TResponse` -- The response.

<a id="keyreused"></a>
<a id="keyreused-unprocessableentity"></a>

## KeyReused(UnprocessableEntity)

- Name: `KeyReused(UnprocessableEntity)`
- Modifiers: `abstract`
- Returns: `TResponse`

The response to a key sent again with a different request, or to one that is not taken: the response's `UnprocessableEntity` case, or its `Problem` case.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract TResponse IIdempotentRequest<TRequest, KeyReused(UnprocessableEntity problem)
    {
        // ...
    }
}
```

## Parameters

- `problem` ([UnprocessableEntity](/LaunchPad/pr-preview/pr-3771/api/rocket.surgery.launchpad.foundation/unprocessableentity.md))
  The problem.

## Returns

`TResponse` -- The response.

<a id="tryread"></a>
<a id="tryread-readonlymemory-byte-jsonserializeroptions-tresponse"></a>

## TryRead(ReadOnlyMemory<byte>, JsonSerializerOptions, TResponse)

- Name: `TryRead(ReadOnlyMemory<byte>, JsonSerializerOptions, TResponse)`
- Modifiers: `abstract`
- Returns: `bool`

Reads a stored response back; false when the entry is of a case the response no longer has, or one that isn't stored.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract bool IIdempotentRequest<TRequest, TryRead(ReadOnlyMemory<byte> entry, JsonSerializerOptions options, out TResponse response)
    {
        // ...
    }
}
```

## Parameters

- `entry` (`ReadOnlyMemory<byte>`)
  The stored entry.
- `options` (`JsonSerializerOptions`)
  The application's JSON options.
- `response` (`TResponse`)
  The response.

## Returns

`bool` -- Whether it was read.

<a id="write"></a>
<a id="write-tresponse-jsonserializeroptions"></a>

## Write(TResponse, JsonSerializerOptions)

- Name: `Write(TResponse, JsonSerializerOptions)`
- Modifiers: `abstract` `nullable`
- Returns: `byte[]?`

Writes the response as JSON, with the metadata of `options`.

```csharp
public interface IIdempotentRequest<TRequest, TResponse>
{
    public abstract byte[]? IIdempotentRequest<TRequest, Write(TResponse response, JsonSerializerOptions options)
    {
        // ...
    }
}
```

## Parameters

- `response` (`TResponse`)
  The response.
- `options` (`JsonSerializerOptions`)
  The application's JSON options.

## Returns

`byte[]?` -- The entry to store, or null when the response isn't stored: a refusal, a case that answers 401 or 403, which may turn out otherwise for the same caller later, or a problem of a kind LaunchPad doesn't know.
