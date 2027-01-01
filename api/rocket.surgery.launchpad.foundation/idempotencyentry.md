# IdempotencyEntry

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-beta.747`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.8f6d9dd263a51acbd611c09d713c9e23dd4ea0f2/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs)

What the idempotency behavior keeps in the [IIdempotencyStore](/LaunchPad/api/rocket.surgery.launchpad.foundation/iidempotencystore.md) for a key: the hash of the request that first sent it, and either that the request is still running or the response it was answered with (an [IdempotentResponse](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed readonly struct IdempotencyEntry
{
    // ...
}
```

## Properties

- [Hash](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/properties.md#hash) : `string?` `get` -- The hash of the request that first sent the key, or null when the entry is not one the behavior wrote.
- [Response](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/properties.md#response) : `ReadOnlyMemory<byte>` `get` -- The stored response, or null while the request that first sent the key is still running.

## Methods

- [Answered(string, ReadOnlyMemory<byte>)](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#answered-string-readonlymemory-byte) : `byte[]` `static` -- The entry of a key whose first request was answered.
- [HashOf(T, string, JsonSerializerOptions)](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#hashof-t-string-jsonserializeroptions) : `string` `static` -- A hash of a request's JSON, written through the application's JSON options, without the property of its key: SHA-256 of the remaining JSON, as base 64.
- [Open(ReadOnlyMemory<byte>)](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#open-readonlymemory-byte) : [IdempotencyEntry](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry.md) `static` -- Opens a stored entry.
- [Running(string)](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#running-string) : `byte[]` `static` -- The entry of a key whose request is still running. No two are the same, so that a request knows its own entry from that of the same request sent again.
