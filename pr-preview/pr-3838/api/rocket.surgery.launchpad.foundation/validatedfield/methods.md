# ValidatedField Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidatedField](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validatedfield.md)
- Kind: `Methods`
- Members: `3`

One field of a value, or of an object in it.

<a id="contains"></a>
<a id="contains-string"></a>

## Contains(string)

- Name: `Contains(string)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Foundation/Validation/ValidatedFields.cs#L358-L359)

Whether a path is the field's, or leads to something in it.

```csharp
public sealed class ValidatedField
{
    public bool Contains(
        string path)
    {
        // ...
    }
}
```

## Parameters

- `path` (`string`)
  The path.

## Returns

`bool` -- `true` for `Stages`, `Stages[0]` and `Stages[0].Thrust` where the field is `Stages`.

<a id="tryvalidate"></a>
<a id="tryvalidate-validationlimits-validationresult"></a>

## TryValidate(ValidationLimits, ValidationResult)

- Name: `TryValidate(ValidationLimits, ValidationResult)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Foundation/Validation/ValidatedFields.cs#L373-L380)

Validates the field, if none of its rules waits.

```csharp
public sealed class ValidatedField
{
    public bool TryValidate(
        ValidationLimits limits,
        out ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `limits` ([ValidationLimits](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationlimits.md))
  What it may cost, and how many failures the field can have.
- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationresult.md))
  Its failures, whose paths start at the whole value, when the method returns `true`.

## Returns

`bool` -- `false` when a rule of the field is asynchronous.

<a id="validateasync"></a>
<a id="validateasync-validationlimits-cancellationtoken"></a>

## ValidateAsync(ValidationLimits, CancellationToken)

- Name: `ValidateAsync(ValidationLimits, CancellationToken)`
- Returns: `ValueTask<ValidationResult>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3838-merge.Sha.fb12844258501ed33f2dec61d2ff36161b3292ee/foundation/src/Foundation/Validation/ValidatedFields.cs#L390-L394)

Validates the field.

```csharp
public sealed class ValidatedField
{
    public ValueTask<ValidationResult> ValidateAsync(
        ValidationLimits limits,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        // ...
    }
}
```

## Parameters

- `limits` ([ValidationLimits](/LaunchPad/pr-preview/pr-3838/api/rocket.surgery.launchpad.foundation/validationlimits.md))
  What it may cost, and how many failures the field can have.
- `cancellationToken` (`CancellationToken`) `optional`
  The cancellation token.

## Returns

`ValueTask<ValidationResult>` -- Its failures, whose paths start at the whole value.
