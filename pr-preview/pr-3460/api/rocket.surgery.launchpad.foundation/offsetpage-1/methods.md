# OffsetPage<T> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation.md)
- Type: [OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md)
- Kind: `Methods`
- Members: `7`

One page of a list that is read by page number: the items, the page's number and size, and how many items the whole list has. The HTTP servers send a `Link` header with `first` and `last`, and `prev` and `next` where there is one.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md)

```csharp
public record OffsetPage<T>
{
    public OffsetPage<T> <Clone>$()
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
public record OffsetPage<T>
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

<a id="equals-offsetpage-t"></a>

## Equals(OffsetPage<T>)

- Name: `Equals(OffsetPage<T>)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record OffsetPage<T>
{
    public bool Equals(
        OffsetPage<T>? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))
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
public record OffsetPage<T>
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
<a id="op-equality-offsetpage-t-offsetpage-t"></a>

## op_Equality(OffsetPage<T>, OffsetPage<T>)

- Name: `op_Equality(OffsetPage<T>, OffsetPage<T>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OffsetPage<T>
{
    public static bool operator ==(
        OffsetPage<T>? left,
        OffsetPage<T>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))
- `right` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))

<a id="op-inequality"></a>
<a id="op-inequality-offsetpage-t-offsetpage-t"></a>

## op_Inequality(OffsetPage<T>, OffsetPage<T>)

- Name: `op_Inequality(OffsetPage<T>, OffsetPage<T>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OffsetPage<T>
{
    public static bool operator !=(
        OffsetPage<T>? left,
        OffsetPage<T>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))
- `right` ([OffsetPage<T>](/LaunchPad/pr-preview/pr-3460/api/rocket.surgery.launchpad.foundation/offsetpage-1.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record OffsetPage<T>
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
