# Reject Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Reject](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md)
- Kind: `Methods`
- Members: `8`

The event can never be handled. The message goes to the dead-letter queue at once.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [Reject](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md)

```csharp
public record Reject
{
    public Reject <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-string"></a>

## Deconstruct(string)

- Name: `Deconstruct(string)`

```csharp
public record Reject
{
    public void Deconstruct(
        out string Reason)
    {
        // ...
    }
}
```

## Parameters

- `Reason` (`string`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record Reject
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

<a id="equals-reject"></a>

## Equals(Reject?)

- Name: `Equals(Reject?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record Reject
{
    public bool Equals(
        Reject? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([Reject?](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md))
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
public record Reject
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
<a id="op-equality-reject-reject"></a>

## op_Equality(Reject?, Reject?)

- Name: `op_Equality(Reject?, Reject?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Reject
{
    public static bool operator ==(
        Reject? left,
        Reject? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Reject?](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md))
- `right` ([Reject?](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md))

<a id="op-inequality"></a>
<a id="op-inequality-reject-reject"></a>

## op_Inequality(Reject?, Reject?)

- Name: `op_Inequality(Reject?, Reject?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Reject
{
    public static bool operator !=(
        Reject? left,
        Reject? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Reject?](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md))
- `right` ([Reject?](/LaunchPad/pr-preview/pr-3564/api/rocket.surgery.launchpad.foundation.events/reject.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record Reject
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
