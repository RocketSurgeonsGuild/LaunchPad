# IdempotencyEntry Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotencyEntry](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotencyentry.md)
- Kind: `Properties`
- Members: `2`

What the idempotency behavior keeps in the [IIdempotencyStore](/LaunchPad/api/rocket.surgery.launchpad.foundation/iidempotencystore.md) for a key: the hash of the request that first sent it, and either that the request is still running or the response it was answered with (an [IdempotentResponse](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)).

<a id="hash"></a>

## Hash

- Name: `Hash`
- Modifiers: `nullable` `get`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L22)

The hash of the request that first sent the key, or null when the entry is not one the behavior wrote.

```csharp
public string? Hash { get; }
```

<a id="response"></a>

## Response

- Name: `Response`
- Modifiers: `nullable` `get`
- Returns: `ReadOnlyMemory<byte>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.825fcb52bee50537c7a0aacb38b069ce43cd4e6c/foundation/src/Foundation/Idempotency/IdempotencyEntry.cs#L25)

The stored response, or null while the request that first sent the key is still running.

```csharp
public ReadOnlyMemory<byte>? Response { get; }
```
