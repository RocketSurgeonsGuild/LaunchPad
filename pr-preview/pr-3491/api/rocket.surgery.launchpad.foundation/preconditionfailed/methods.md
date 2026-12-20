# PreconditionFailed Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation.md)
- Type: [PreconditionFailed](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md)
- Kind: `Methods`
- Members: `9`

The caller's copy is out of date: the version it sent (an `If-Match` entity tag) is no longer the current one, so the change wasn't made. HTTP 412, gRPC `Aborted`, GraphQL `PRECONDITION_FAILED`.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Modifiers: `override`
- Returns: [PreconditionFailed](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md)

```csharp
public record PreconditionFailed
{
    public override PreconditionFailed <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string"></a>

## Deconstruct(string?)

- Name: `Deconstruct(string?)`

```csharp
public record PreconditionFailed
{
    public void Deconstruct(
        out string? Detail)
    {
        // ...
    }
}
```

## Parameters

- `Detail` (`string?`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record PreconditionFailed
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

<a id="equals-problem"></a>

## Equals(Problem?)

- Name: `Equals(Problem?)`
- Modifiers: `override`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record PreconditionFailed
{
    public sealed override bool Equals(
        Problem? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([Problem?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/problem.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="equals-preconditionfailed"></a>

## Equals(PreconditionFailed?)

- Name: `Equals(PreconditionFailed?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record PreconditionFailed
{
    public bool Equals(
        PreconditionFailed? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([PreconditionFailed?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md))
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
public record PreconditionFailed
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
<a id="op-equality-preconditionfailed-preconditionfailed"></a>

## op_Equality(PreconditionFailed?, PreconditionFailed?)

- Name: `op_Equality(PreconditionFailed?, PreconditionFailed?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record PreconditionFailed
{
    public static bool operator ==(
        PreconditionFailed? left,
        PreconditionFailed? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([PreconditionFailed?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md))
- `right` ([PreconditionFailed?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md))

<a id="op-inequality"></a>
<a id="op-inequality-preconditionfailed-preconditionfailed"></a>

## op_Inequality(PreconditionFailed?, PreconditionFailed?)

- Name: `op_Inequality(PreconditionFailed?, PreconditionFailed?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record PreconditionFailed
{
    public static bool operator !=(
        PreconditionFailed? left,
        PreconditionFailed? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([PreconditionFailed?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md))
- `right` ([PreconditionFailed?](/LaunchPad/pr-preview/pr-3491/api/rocket.surgery.launchpad.foundation/preconditionfailed.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record PreconditionFailed
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
