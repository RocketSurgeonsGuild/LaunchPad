# IdempotencyEntry

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1767`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3731-merge.Sha.f4e782c4b4a1ab20aa69ee31d54109701bad61f9/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs)

What the idempotency behavior keeps in the [IIdempotencyStore](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/iidempotencystore.md) for a key: the hash of the request that first sent it, and either that the request is still running or the response it was answered with (an [IdempotentResponse](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)).

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed readonly struct IdempotencyEntry
{
    // ...
}
```

## Properties

- [Hash](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/properties.md#hash) : `string?` `get` -- The hash of the request that first sent the key, or null when the entry is not one the behavior wrote.
- [Response](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/properties.md#response) : `ReadOnlyMemory<byte>` `get` -- The stored response, or null while the request that first sent the key is still running.

## Methods

- [Answered(string, ReadOnlyMemory<byte>)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#answered-string-readonlymemory-byte) : `byte[]` `static` -- The entry of a key whose first request was answered.
- [HashOf(T, string, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#hashof-t-string-jsonserializeroptions) : `string` `static` -- A hash of a request's JSON, written through the application's JSON options, without the property of its key: SHA-256 of the remaining JSON, as base 64.
- [Open(ReadOnlyMemory<byte>)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#open-readonlymemory-byte) : [IdempotencyEntry](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry.md) `static` -- Opens a stored entry.
- [Running(string)](/LaunchPad/pr-preview/pr-3731/api/rocket.surgery.launchpad.foundation/idempotencyentry/methods.md#running-string) : `byte[]` `static` -- The entry of a key whose request is still running. No two are the same, so that a request knows its own entry from that of the same request sent again.
