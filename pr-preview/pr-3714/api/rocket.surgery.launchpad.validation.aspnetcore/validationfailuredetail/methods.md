# ValidationFailureDetail Methods

- Package: [Rocket.Surgery.LaunchPad.Validation.AspNetCore](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore.md)
- Type: [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md)
- Kind: `Methods`
- Members: `9`

One rule a request did not meet.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Modifiers: `virtual`
- Returns: [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md)

```csharp
public record ValidationFailureDetail
{
    public virtual ValidationFailureDetail <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string-string-string-string-idictionary-string-string"></a>

## Deconstruct(string, string, string, string, IDictionary<string, string?>)

- Name: `Deconstruct(string, string, string, string, IDictionary<string, string?>)`

```csharp
public record ValidationFailureDetail
{
    public void Deconstruct(
        out string Path,
        out string Code,
        out string Message,
        out string Severity,
        out IDictionary<string, string?> Arguments)
    {
        // ...
    }
}
```

## Parameters

- `Path` (`string`)
- `Code` (`string`)
- `Message` (`string`)
- `Severity` (`string`)
- `Arguments` (`IDictionary<string, string?>`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record ValidationFailureDetail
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

<a id="equals-validationfailuredetail"></a>

## Equals(ValidationFailureDetail?)

- Name: `Equals(ValidationFailureDetail?)`
- Modifiers: `virtual`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record ValidationFailureDetail
{
    public virtual bool Equals(
        ValidationFailureDetail? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ValidationFailureDetail?](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="from"></a>
<a id="from-validationfailure"></a>

## From(ValidationFailure)

- Name: `From(ValidationFailure)`
- Modifiers: `static`
- Returns: [ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md)
- Source: [GitHub](https://github.com/RocketSurgeonsGuild/LaunchPad/blob/Branch.pull-3714-merge.Sha.f38d105e57c5ef4cb5b4f8eec76f97ddd0625c76/foundation/src/Validation.AspNetCore/Validation/ValidationFailedProblemDetails.cs#L70-L77)

Creates the detail of a failure.

```csharp
public record ValidationFailureDetail
{
    public static ValidationFailureDetail From(
        ValidationFailure failure)
    {
        // ...
    }
}
```

## Parameters

- `failure` (`ValidationFailure`)
  The failure.

## Returns

[ValidationFailureDetail](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md) -- The detail.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`

Serves as the default hash function.

```csharp
public record ValidationFailureDetail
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
<a id="op-equality-validationfailuredetail-validationfailuredetail"></a>

## op_Equality(ValidationFailureDetail?, ValidationFailureDetail?)

- Name: `op_Equality(ValidationFailureDetail?, ValidationFailureDetail?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationFailureDetail
{
    public static bool operator ==(
        ValidationFailureDetail? left,
        ValidationFailureDetail? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationFailureDetail?](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md))
- `right` ([ValidationFailureDetail?](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md))

<a id="op-inequality"></a>
<a id="op-inequality-validationfailuredetail-validationfailuredetail"></a>

## op_Inequality(ValidationFailureDetail?, ValidationFailureDetail?)

- Name: `op_Inequality(ValidationFailureDetail?, ValidationFailureDetail?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationFailureDetail
{
    public static bool operator !=(
        ValidationFailureDetail? left,
        ValidationFailureDetail? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationFailureDetail?](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md))
- `right` ([ValidationFailureDetail?](/LaunchPad/pr-preview/pr-3714/api/rocket.surgery.launchpad.validation.aspnetcore/validationfailuredetail.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record ValidationFailureDetail
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
