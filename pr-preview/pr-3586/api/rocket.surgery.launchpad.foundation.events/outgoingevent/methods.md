# OutgoingEvent Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutgoingEvent](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)
- Kind: `Methods`
- Members: `7`

A published event on its way to a broker: its JSON, and what the outbox kept of its publish.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [OutgoingEvent](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md)

```csharp
public record OutgoingEvent
{
    public OutgoingEvent <Clone>$()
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
public record OutgoingEvent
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

<a id="equals-outgoingevent"></a>

## Equals(OutgoingEvent?)

- Name: `Equals(OutgoingEvent?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record OutgoingEvent
{
    public bool Equals(
        OutgoingEvent? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([OutgoingEvent?](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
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
public record OutgoingEvent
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
<a id="op-equality-outgoingevent-outgoingevent"></a>

## op_Equality(OutgoingEvent?, OutgoingEvent?)

- Name: `op_Equality(OutgoingEvent?, OutgoingEvent?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OutgoingEvent
{
    public static bool operator ==(
        OutgoingEvent? left,
        OutgoingEvent? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutgoingEvent?](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
- `right` ([OutgoingEvent?](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))

<a id="op-inequality"></a>
<a id="op-inequality-outgoingevent-outgoingevent"></a>

## op_Inequality(OutgoingEvent?, OutgoingEvent?)

- Name: `op_Inequality(OutgoingEvent?, OutgoingEvent?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record OutgoingEvent
{
    public static bool operator !=(
        OutgoingEvent? left,
        OutgoingEvent? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutgoingEvent?](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))
- `right` ([OutgoingEvent?](/LaunchPad/pr-preview/pr-3586/api/rocket.surgery.launchpad.foundation.events/outgoingevent.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record OutgoingEvent
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
