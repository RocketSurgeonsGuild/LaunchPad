# Done Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Done](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md)
- Kind: `Methods`
- Members: `7`

The event is handled, and the message is taken off the subscription.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [Done](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md)

```csharp
public record Done
{
    public Done <Clone>$()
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
public record Done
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

<a id="equals-done"></a>

## Equals(Done?)

- Name: `Equals(Done?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record Done
{
    public bool Equals(
        Done? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([Done?](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md))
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
public record Done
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
<a id="op-equality-done-done"></a>

## op_Equality(Done?, Done?)

- Name: `op_Equality(Done?, Done?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Done
{
    public static bool operator ==(
        Done? left,
        Done? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Done?](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md))
- `right` ([Done?](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md))

<a id="op-inequality"></a>
<a id="op-inequality-done-done"></a>

## op_Inequality(Done?, Done?)

- Name: `op_Inequality(Done?, Done?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Done
{
    public static bool operator !=(
        Done? left,
        Done? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Done?](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md))
- `right` ([Done?](/LaunchPad/pr-preview/pr-3694/api/rocket.surgery.launchpad.foundation.events/done.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record Done
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
