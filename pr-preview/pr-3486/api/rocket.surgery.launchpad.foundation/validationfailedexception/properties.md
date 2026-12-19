# ValidationFailedException Properties

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3486/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationFailedException](/LaunchPad/pr-preview/pr-3486/api/rocket.surgery.launchpad.foundation/validationfailedexception.md)
- Kind: `Properties`
- Members: `1`

A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem details over HTTP, `InvalidArgument` over gRPC, one error for each failure in GraphQL.

<a id="result"></a>

## Result

- Name: `Result`
- Modifiers: `get`
- Returns: [ValidationResult](/LaunchPad/pr-preview/pr-3486/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3486-merge.Sha.43e646346f1c9d0539774f6772d3f39264663130/src/Foundation/Validation/ValidationFailedException.cs#L37)

The result of the validation: its errors, and the warnings and information that came with them.

```csharp
public ValidationResult Result { get; }
```
