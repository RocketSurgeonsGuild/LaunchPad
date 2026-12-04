# ValidationFailedException Properties

- Package: [Rocket.Surgery.LaunchPad.Validation](/LaunchPad/api/rocket.surgery.launchpad.validation.md)
- Type: [ValidationFailedException](/LaunchPad/api/rocket.surgery.launchpad.validation/validationfailedexception.md)
- Kind: `Properties`
- Members: `1`

A value did not meet its rules. It carries the result, which each transport answers in its own error shape: a 422 with problem details over HTTP, `InvalidArgument` over gRPC, one error for each failure in GraphQL.

<a id="result"></a>

## Result

- Name: `Result`
- Modifiers: `get`
- Returns: [ValidationResult](/LaunchPad/api/rocket.surgery.launchpad.validation/validationresult.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.main.Sha.aadfd48c6fb105433e39a9a70bacea06bc9cb851/src/Validation/ValidationFailedException.cs#L37)

The result of the validation: its errors, and the warnings and information that came with them.

```csharp
public ValidationResult Result { get; }
```
