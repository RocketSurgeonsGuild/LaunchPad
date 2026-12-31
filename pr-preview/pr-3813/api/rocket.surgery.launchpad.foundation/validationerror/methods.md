# ValidationError Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation.md)
- Type: [ValidationError](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md)
- Kind: `Methods`
- Members: `8`

One reason a request is not valid, as every transport tells its client: in the `Errors` of [Invalid](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/invalid.md) and [UnprocessableEntity](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/unprocessableentity.md), by the path of the member it is about.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [ValidationError](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md)

```csharp
public record ValidationError
{
    public ValidationError <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string-string"></a>

## Deconstruct(string, string)

- Name: `Deconstruct(string, string)`

```csharp
public record ValidationError
{
    public void Deconstruct(
        out string Code,
        out string Message)
    {
        // ...
    }
}
```

## Parameters

- `Code` (`string`)
- `Message` (`string`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record ValidationError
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

<a id="equals-validationerror"></a>

## Equals(ValidationError?)

- Name: `Equals(ValidationError?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record ValidationError
{
    public bool Equals(
        ValidationError? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([ValidationError?](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`

Serves as the default hash function.

```csharp
public record ValidationError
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
<a id="op-equality-validationerror-validationerror"></a>

## op_Equality(ValidationError?, ValidationError?)

- Name: `op_Equality(ValidationError?, ValidationError?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationError
{
    public static bool operator ==(
        ValidationError? left,
        ValidationError? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationError?](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md))
- `right` ([ValidationError?](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md))

<a id="op-inequality"></a>
<a id="op-inequality-validationerror-validationerror"></a>

## op_Inequality(ValidationError?, ValidationError?)

- Name: `op_Inequality(ValidationError?, ValidationError?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record ValidationError
{
    public static bool operator !=(
        ValidationError? left,
        ValidationError? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([ValidationError?](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md))
- `right` ([ValidationError?](/LaunchPad/pr-preview/pr-3813/api/rocket.surgery.launchpad.foundation/validationerror.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record ValidationError
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
