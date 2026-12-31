# IncomingEvent Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [IncomingEvent](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md)
- Kind: `Methods`
- Members: `7`

One delivery of an event by a broker: its JSON, and what the message says about its publish.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [IncomingEvent](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md)

```csharp
public record IncomingEvent
{
    public IncomingEvent <Clone>$()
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
public record IncomingEvent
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

<a id="equals-incomingevent"></a>

## Equals(IncomingEvent?)

- Name: `Equals(IncomingEvent?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record IncomingEvent
{
    public bool Equals(
        IncomingEvent? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([IncomingEvent?](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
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
public record IncomingEvent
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
<a id="op-equality-incomingevent-incomingevent"></a>

## op_Equality(IncomingEvent?, IncomingEvent?)

- Name: `op_Equality(IncomingEvent?, IncomingEvent?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record IncomingEvent
{
    public static bool operator ==(
        IncomingEvent? left,
        IncomingEvent? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([IncomingEvent?](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
- `right` ([IncomingEvent?](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))

<a id="op-inequality"></a>
<a id="op-inequality-incomingevent-incomingevent"></a>

## op_Inequality(IncomingEvent?, IncomingEvent?)

- Name: `op_Inequality(IncomingEvent?, IncomingEvent?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record IncomingEvent
{
    public static bool operator !=(
        IncomingEvent? left,
        IncomingEvent? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([IncomingEvent?](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))
- `right` ([IncomingEvent?](/LaunchPad/pr-preview/pr-3742/api/rocket.surgery.launchpad.foundation.events/incomingevent.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record IncomingEvent
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
