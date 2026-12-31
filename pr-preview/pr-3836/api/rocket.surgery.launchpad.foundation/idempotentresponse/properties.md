# IdempotentResponse Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation.md)
- Type: [IdempotentResponse](/LaunchPad/pr-preview/pr-3836/api/rocket.surgery.launchpad.foundation/idempotentresponse.md)
- Kind: `Properties`
- Members: `1`

A stored response: the name of its case and the case's value, written and read through the metadata of the application's JSON options, never by reflection. The `Foundation.IIdempotentRequest`2` s LaunchPad's analyzer writes use it.

<a id="case"></a>

## Case

- Name: `Case`
- Modifiers: `nullable` `get`
- Returns: `string?`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3836-merge.Sha.43dac66dc4646e81e05d387790949d6fce92e431/foundation/src/Foundation/Idempotency/IdempotentResponse.cs#L23)

The name of the case the stored response is, or null when the entry is not a stored response.

```csharp
public string? Case { get; }
```
