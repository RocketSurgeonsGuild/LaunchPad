# IIdempotentRequest<TRequest, TResponse>

- Kind: `interface`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/IIdempotentRequest.cs)

What the idempotency behavior needs to know of a request with an `[IdempotencyKey]` member: its key, and how to store and read back its response. LaunchPad's analyzer writes and registers one for every such request, where the request is declared.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public interface IIdempotentRequest<TRequest, TResponse>
{
    // ...
}
```

## Type Parameters

- `TRequest` -- The request.
- `TResponse` -- Its response.

## Properties

- [Operation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/properties.md#operation) : `string` `abstract` `get` -- The name of the operation, which the key of each of its requests is stored under.

## Methods

- [GetKey(TRequest)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#getkey-trequest) : `string?` `abstract` -- The key the caller sent, or null when it sent none.
- [Hash(TRequest, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#hash-trequest-jsonserializeroptions) : `string` `abstract` -- A hash of the request's JSON, written through the application's JSON options without the key member: a key sent again with a request whose hash differs was reused for a different request.
- [KeyInUse(Conflict)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#keyinuse-conflict) : `TResponse` `abstract` -- The response to a key whose first request is still running: the response's `Conflict` case, or its `Problem` case.
- [KeyReused(UnprocessableEntity)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#keyreused-unprocessableentity) : `TResponse` `abstract` -- The response to a key sent again with a different request, or to one that is not taken: the response's `UnprocessableEntity` case, or its `Problem` case.
- [TryRead(ReadOnlyMemory<byte>, JsonSerializerOptions, TResponse)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#tryread-readonlymemory-byte-jsonserializeroptions-tresponse) : `bool` `abstract` -- Reads a stored response back; false when the entry is of a case the response no longer has, or one that isn't stored.
- [Write(TResponse, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotentrequest-2/methods.md#write-tresponse-jsonserializeroptions) : `byte[]?` `abstract` -- Writes the response as JSON, with the metadata of `options`.
