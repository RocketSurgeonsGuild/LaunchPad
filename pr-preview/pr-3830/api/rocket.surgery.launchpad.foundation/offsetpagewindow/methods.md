# OffsetPageWindow Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPageWindow](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md)
- Kind: `Methods`
- Members: `7`

What a list operation reads for a page: the page and its size, within the limits of the application, and how many items come before it.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [OffsetPageWindow](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md)

```csharp
public record OffsetPageWindow
{
    public OffsetPageWindow <Clone>$()
    {
        // ...
    }
}
```

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record OffsetPageWindow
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

<a id="equals-offsetpagewindow"></a>

## Equals(OffsetPageWindow?)

- Name: `Equals(OffsetPageWindow?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record OffsetPageWindow
{
    public bool Equals(
        OffsetPageWindow? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([OffsetPageWindow?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md))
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
public record OffsetPageWindow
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
<a id="op-equality-offsetpagewindow-offsetpagewindow"></a>

## op_Equality(OffsetPageWindow?, OffsetPageWindow?)

- Name: `op_Equality(OffsetPageWindow?, OffsetPageWindow?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OffsetPageWindow
{
    public static bool operator ==(
        OffsetPageWindow? left,
        OffsetPageWindow? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OffsetPageWindow?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md))
- `right` ([OffsetPageWindow?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md))

<a id="op-inequality"></a>
<a id="op-inequality-offsetpagewindow-offsetpagewindow"></a>

## op_Inequality(OffsetPageWindow?, OffsetPageWindow?)

- Name: `op_Inequality(OffsetPageWindow?, OffsetPageWindow?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OffsetPageWindow
{
    public static bool operator !=(
        OffsetPageWindow? left,
        OffsetPageWindow? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OffsetPageWindow?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md))
- `right` ([OffsetPageWindow?](/LaunchPad/pr-preview/pr-3830/api/rocket.surgery.launchpad.foundation/offsetpagewindow.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record OffsetPageWindow
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
