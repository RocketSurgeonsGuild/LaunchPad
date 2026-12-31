# IdempotentResponse Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotentResponse](/LaunchPad/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)
- Kind: `Properties`
- Members: `1`

A stored response: the name of its case and the case's value, written and read through the metadata of the application's JSON options, never by reflection. The `Foundation.IIdempotentRequest`2` s LaunchPad's analyzer writes use it.

<a id="case"></a>

## Case

- Name: `Case`
- Modifiers: `nullable` `get`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.73b978e73763910df8e134e95e0b6687facf7872/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L23)

The name of the case the stored response is, or null when the entry is not a stored response.

```csharp
public string? Case { get; }
```
