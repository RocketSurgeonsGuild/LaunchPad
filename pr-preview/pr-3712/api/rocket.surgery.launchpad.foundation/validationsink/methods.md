# ValidationSink Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationSink](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink.md)
- Kind: `Methods`
- Members: `8`

Collects the failures of one validation. The generated validators and their rule methods write to it; an application has no use for it unless it writes a validator by hand.

<a id="add"></a>
<a id="add-string-string-string-validationseverity-readonlyspan-keyvaluepair-string-object"></a>

## Add(string, string, string, ValidationSeverity, ReadOnlySpan<KeyValuePair<string, object?>>)

- Name: `Add(string, string, string, ValidationSeverity, ReadOnlySpan<KeyValuePair<string, object?>>)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L94-L96)

Adds a failure.

```csharp
public struct ValidationSink
{
    public void Add(
        string member,
        string code,
        string template,
        ValidationSeverity severity,
        params ReadOnlySpan<KeyValuePair<string, object?>> arguments)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member the rule is about, or empty for the value itself.
- `code` (`string`)
  The rule's code.
- `template` (`string`)
  The message template.
- `severity` ([ValidationSeverity](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationseverity.md))
  How serious the failure is.
- `arguments` (`ReadOnlySpan<KeyValuePair<string, object?>>`)
  The values of the template's placeholders.

<a id="add-validationfailure"></a>

## Add(ValidationFailure)

- Name: `Add(ValidationFailure)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L104-L107)

Adds a failure that is already made. Its path is taken as it is.

```csharp
public struct ValidationSink
{
    public void Add(
        ValidationFailure failure)
    {
        // ...
    }
}
```

## Parameters

- `failure` ([ValidationFailure](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationfailure.md))
  The failure.

<a id="add-validationresult"></a>

## Add(ValidationResult)

- Name: `Add(ValidationResult)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L115-L119)

Adds the failures of another validation, each under the current path.

```csharp
public struct ValidationSink
{
    public void Add(
        ValidationResult result)
    {
        // ...
    }
}
```

## Parameters

- `result` ([ValidationResult](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationresult.md))
  The result of validating the value at the current path.

<a id="argument"></a>
<a id="argument-string-object"></a>

## Argument(string, object?)

- Name: `Argument(string, object?)`
- Modifiers: `static`
- Returns: `KeyValuePair<string, object?>`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L46)

The value of a message's placeholder.

```csharp
public struct ValidationSink
{
    public static KeyValuePair<string, object?> Argument(
        string name,
        object? value)
    {
        // ...
    }
}
```

## Parameters

- `name` (`string`)
  The placeholder's name.
- `value` (`object?`)
  Its value.

## Returns

`KeyValuePair<string, object?>` -- The pair [ValidationSink.Add(string, string, string, ValidationSeverity, ReadOnlySpan<KeyValuePair<string, object?>>)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#add-string-string-string-validationseverity-readonlyspan-keyvaluepair-string-object) takes.

<a id="enter"></a>
<a id="enter-string"></a>

## Enter(string)

- Name: `Enter(string)`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L55-L57)

Moves into a member of the value being validated, so the failures added from here on are under it.

```csharp
public struct ValidationSink
{
    public string Enter(
        string member)
    {
        // ...
    }
}
```

## Parameters

- `member` (`string`)
  The member's name.

## Returns

`string` -- The path to give back to [ValidationSink.Leave(string)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#leave-string).

<a id="enter-int"></a>

## Enter(int)

- Name: `Enter(int)`
- Returns: `string`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L67-L69)

Moves into an item of the collection being validated.

```csharp
public struct ValidationSink
{
    public string Enter(
        int index)
    {
        // ...
    }
}
```

## Parameters

- `index` (`int`)
  The item's position.

## Returns

`string` -- The path to give back to [ValidationSink.Leave(string)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#leave-string).

<a id="leave"></a>
<a id="leave-string"></a>

## Leave(string)

- Name: `Leave(string)`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L76)

Moves back to where [ValidationSink.Enter(string)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#enter-string) was called.

```csharp
public struct ValidationSink
{
    public void Leave(
        string previous)
    {
        // ...
    }
}
```

## Parameters

- `previous` (`string`)
  What [ValidationSink.Enter(string)](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationsink/methods.md#enter-string) returned.

<a id="toresult"></a>

## ToResult

- Name: `ToResult`
- Returns: [ValidationResult](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationresult.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3712-merge.Sha.558c5a215a16fbf3ca15df41111557dbb10e882f/foundation/src/Foundation/Validation/ValidationSink.cs#L125)

The result of the validation.

```csharp
public struct ValidationSink
{
    public readonly ValidationResult ToResult()
    {
        // ...
    }
}
```

## Returns

[ValidationResult](/LaunchPad/pr-preview/pr-3712/api/rocket.surgery.launchpad.foundation/validationresult.md) -- Every failure added.
