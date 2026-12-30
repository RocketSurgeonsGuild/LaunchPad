# ValidationFailure Constructors

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationFailure](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- Kind: `Constructors`
- Members: `2`

One rule a value did not meet.

<a id="constructor"></a>
<a id="constructor-string-string-string-validationseverity-immutablearray-keyvaluepair-string-object"></a>

## ValidationFailure(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)

- Name: `Constructor(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/Validation/ValidationFailure.cs#L16-L22)

One rule a value did not meet.

```csharp
public record ValidationFailure
{
    public ValidationFailure(
        string Path,
        string Code,
        string Message,
        ValidationSeverity Severity,
        ImmutableArray<KeyValuePair<string, object?>> Arguments)
    {
        // ...
    }
}
```

## Parameters

- `Path` (`string`)
  The member the rule is about, from the validated value: `Stages[2].Thrust`. Empty for a rule about the whole value.
- `Code` (`string`)
  The rule's code, which stays the same whatever the message says: `MaxLength`.
- `Message` (`string`)
  The message, with its placeholders filled in.
- `Severity` ([ValidationSeverity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationseverity.md))
  How serious the failure is.
- `Arguments` (`ImmutableArray<KeyValuePair<string, object?>>`)
  The values of the message's placeholders, by name, for a caller that writes the message itself.

<a id="constructor-string-string-string-validationseverity"></a>

## ValidationFailure(string, string, string, ValidationSeverity)

- Name: `Constructor(string, string, string, ValidationSeverity)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3741-merge.Sha.8c3b9748e0b07dcc6e84121791d58b9e6141b453/foundation/src/Foundation/Validation/ValidationFailure.cs#L32)

Creates a failure with no placeholder values.

```csharp
public record ValidationFailure
{
    public ValidationFailure(
        string path,
        string code,
        string message,
        ValidationSeverity severity = ValidationSeverity.Error)
    {
        // ...
    }
}
```

## Parameters

- `path` (`string`)
  The member the rule is about.
- `code` (`string`)
  The rule's code.
- `message` (`string`)
  The message.
- `severity` ([ValidationSeverity](/LaunchPad/pr-preview/pr-3741/api/rocket.surgery.launchpad.foundation/validationseverity.md)) `optional`
  How serious the failure is.
