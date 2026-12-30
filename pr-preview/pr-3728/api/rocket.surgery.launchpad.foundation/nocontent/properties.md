# NoContent Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.foundation.md)
- Type: [NoContent](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.foundation/nocontent.md)
- Kind: `Properties`
- Members: `1`

The value case of a union response that answers with nothing: `union DeleteRocketResult(NoContent, NotFound)`. HTTP 204, gRPC `Empty`, GraphQL `true`.

<a id="value"></a>

## Value

- Name: `Value`
- Modifiers: `static` `get`
- Returns: [NoContent](/LaunchPad/pr-preview/pr-3728/api/rocket.surgery.launchpad.foundation/nocontent.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3728-merge.Sha.d40025fabd5301ae769ae9dfe277ffd93fba6b0f/foundation/src/Foundation/Problems.cs#L43)

The value.

```csharp
public static NoContent Value { get; }
```
