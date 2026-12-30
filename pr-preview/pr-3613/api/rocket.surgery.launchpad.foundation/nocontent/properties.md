# NoContent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation.md)
- Type: [NoContent](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation/nocontent.md)
- Kind: `Properties`
- Members: `1`

The value case of a union response that answers with nothing: `union DeleteRocketResult(NoContent, NotFound)`. HTTP 204, gRPC `Empty`, GraphQL `true`.

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `static` `get`
- Returns: [NoContent](/LaunchPad/pr-preview/pr-3613/api/rocket.surgery.launchpad.foundation/nocontent.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3613-merge.Sha.8e999efd5d3dc93e276ef0c00ab440f5e44aaa3c/src/Foundation/Problems.cs#L43)

The value.

```csharp
public static NoContent Value { get; }
```
