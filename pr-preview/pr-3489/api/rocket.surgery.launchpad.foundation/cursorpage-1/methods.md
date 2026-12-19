# CursorPage<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation.md)
- Type: [CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md)
- Kind: `Methods`
- Members: `7`

One page of a list that is read with a cursor: the items, and the cursor of the next page. The HTTP servers send a `Link` header with `rel="next"` when there is a next page.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md)

```csharp
public record CursorPage<T>
{
    public CursorPage<T> <Clone>$()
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
public record CursorPage<T>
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

<a id="equals-cursorpage-t"></a>

## Equals(CursorPage<T>)

- Name: `Equals(CursorPage<T>)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record CursorPage<T>
{
    public bool Equals(
        CursorPage<T>? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md))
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
public record CursorPage<T>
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
<a id="op-equality-cursorpage-t-cursorpage-t"></a>

## op_Equality(CursorPage<T>, CursorPage<T>)

- Name: `op_Equality(CursorPage<T>, CursorPage<T>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record CursorPage<T>
{
    public static bool operator ==(
        CursorPage<T>? left,
        CursorPage<T>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md))
- `right` ([CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md))

<a id="op-inequality"></a>
<a id="op-inequality-cursorpage-t-cursorpage-t"></a>

## op_Inequality(CursorPage<T>, CursorPage<T>)

- Name: `op_Inequality(CursorPage<T>, CursorPage<T>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record CursorPage<T>
{
    public static bool operator !=(
        CursorPage<T>? left,
        CursorPage<T>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md))
- `right` ([CursorPage<T>](/LaunchPad/pr-preview/pr-3489/api/rocket.surgery.launchpad.foundation/cursorpage-1.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record CursorPage<T>
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
