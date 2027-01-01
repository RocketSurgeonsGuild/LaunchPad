# ValidationFailure Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationFailure](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md)
- Kind: `Methods`
- Members: `9`

One rule a value did not meet.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [ValidationFailure](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md)

```csharp
public record ValidationFailure
{
    public ValidationFailure <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string-string-string-validationseverity-immutablearray-keyvaluepair-string-object"></a>

## Deconstruct(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)

- Name: `Deconstruct(string, string, string, ValidationSeverity, ImmutableArray<KeyValuePair<string, object?>>)`

```csharp
public record ValidationFailure
{
    public void Deconstruct(
        out string Path,
        out string Code,
        out string Message,
        out ValidationSeverity Severity,
        out ImmutableArray<KeyValuePair<string, object?>> Arguments)
    {
        // ...
    }
}
```

## Parameters

- `Path` (`string`)
- `Code` (`string`)
- `Message` (`string`)
- `Severity` ([ValidationSeverity](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationseverity.md))
- `Arguments` (`ImmutableArray<KeyValuePair<string, object?>>`)

<a id="equals"></a>
<a id="equals-validationfailure"></a>

## Equals(ValidationFailure?)

- Name: `Equals(ValidationFailure?)`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/Validation/ValidationFailure.cs#L36-L42)

Indicates whether the current object is equal to another object of the same type.

```csharp
public record ValidationFailure
{
    public bool Equals(
        ValidationFailure? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ValidationFailure?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/Validation/ValidationFailure.cs#L36-L42)

Determines whether the specified object is equal to the current object.

```csharp
public record ValidationFailure
{
    public override bool Equals(
        object? obj)
    {
        // ...
    }
}
```

## Parameters

- `obj` (`object?`)
  The object to compare with the current object.

## Returns

`bool` -- `true` if the specified object is equal to the current object; otherwise, `false`.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/Validation/ValidationFailure.cs#L47-L57)

Serves as the default hash function.

```csharp
public record ValidationFailure
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A hash code for the current object.

<a id="op-equality"></a>
<a id="op-equality-validationfailure-validationfailure"></a>

## op_Equality(ValidationFailure?, ValidationFailure?)

- Name: `op_Equality(ValidationFailure?, ValidationFailure?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationFailure
{
    public static bool operator ==(
        ValidationFailure? left,
        ValidationFailure? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationFailure?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md))
- `right` ([ValidationFailure?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md))

<a id="op-inequality"></a>
<a id="op-inequality-validationfailure-validationfailure"></a>

## op_Inequality(ValidationFailure?, ValidationFailure?)

- Name: `op_Inequality(ValidationFailure?, ValidationFailure?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationFailure
{
    public static bool operator !=(
        ValidationFailure? left,
        ValidationFailure? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationFailure?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md))
- `right` ([ValidationFailure?](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationfailure.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record ValidationFailure
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.

<a id="tovalidationerror"></a>

## ToValidationError

- Name: `ToValidationError`
- Returns: [ValidationError](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationerror.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3848-merge.Sha.9ef8805f3337694dd119f98ea81f1e8623f93558/foundation/src/Foundation/Validation/ValidationFailure.cs#L69-L75)

The failure as every transport tells its client: without the value, which the client sent, may be a password, and for a rule about the whole request is everything in it.

```csharp
public record ValidationFailure
{
    public ValidationError ToValidationError()
    {
        // ...
    }
}
```

## Returns

[ValidationError](/LaunchPad/pr-preview/pr-3848/api/rocket.surgery.launchpad.foundation/validationerror.md) -- The code, the message and the values of the message's other placeholders as text.
