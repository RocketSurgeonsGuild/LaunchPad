# IdempotentResponse

- Kind: `struct`
- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation.md)
- Version: `2.0.1-pr.1594`
- Namespace: `Rocket.Surgery.LaunchPad.Foundation`
- Target framework: `net11.0`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3711-merge.Sha.6c005e4b2161cb5b3f01e76e9eebe07783edfbd2/foundation/src/Foundation/Idempotency/IdempotentResponse.cs)

A stored response: the name of its case and the case's value, written and read through the metadata of the application's JSON options, never by reflection. The `Foundation.IIdempotentRequest`2` s LaunchPad's analyzer writes use it.

## Definition

```csharp
namespace Rocket.Surgery.LaunchPad.Foundation;

public sealed readonly struct IdempotentResponse
{
    // ...
}
```

## Properties

- [Case](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/properties.md#case) : `string?` `get` -- The name of the case the stored response is, or null when the entry is not a stored response.

## Methods

- [Open(ReadOnlyMemory<byte>)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/methods.md#open-readonlymemory-byte) : [IdempotentResponse](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse.md) `static` -- Opens a stored entry.
- [Read(JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/methods.md#read-jsonserializeroptions) : `T` -- Reads the case's value.
- [Write(string, T, JsonSerializerOptions)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/methods.md#write-string-t-jsonserializeroptions) : `byte[]` `static` -- Writes a response of a case.
- [Write(string)](/LaunchPad/pr-preview/pr-3711/api/rocket.surgery.launchpad.foundation/idempotentresponse/methods.md#write-string) : `byte[]` `static` -- Writes a response of a case that has no value: the mediator's unit, or a null response.
