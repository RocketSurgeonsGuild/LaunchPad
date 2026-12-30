# Received<TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events.Receiving](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving.md)
- Type: [Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md)
- Kind: `Methods`
- Members: `8`

The Keryx request of an event the application receives. An application derives one sealed type from it for each event its event hosts list with `[Receives<TEvent>]`, beside the event's one handler, which answers an `Events.Outcome`.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Modifiers: `abstract`
- Returns: [Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md)

```csharp
public record Received<TEvent>
{
    public abstract Received<TEvent> <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-tevent"></a>

## Deconstruct(TEvent)

- Name: `Deconstruct(TEvent)`

```csharp
public record Received<TEvent>
{
    public void Deconstruct(
        out TEvent Event)
    {
        // ...
    }
}
```

## Parameters

- `Event` (`TEvent`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record Received<TEvent>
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

<a id="equals-received-tevent"></a>

## Equals(Received<TEvent>)

- Name: `Equals(Received<TEvent>)`
- Modifiers: `virtual`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record Received<TEvent>
{
    public virtual bool Equals(
        Received<TEvent>? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md))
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
public record Received<TEvent>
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
<a id="op-equality-received-tevent-received-tevent"></a>

## op_Equality(Received<TEvent>, Received<TEvent>)

- Name: `op_Equality(Received<TEvent>, Received<TEvent>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Received<TEvent>
{
    public static bool operator ==(
        Received<TEvent>? left,
        Received<TEvent>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md))
- `right` ([Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md))

<a id="op-inequality"></a>
<a id="op-inequality-received-tevent-received-tevent"></a>

## op_Inequality(Received<TEvent>, Received<TEvent>)

- Name: `op_Inequality(Received<TEvent>, Received<TEvent>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Received<TEvent>
{
    public static bool operator !=(
        Received<TEvent>? left,
        Received<TEvent>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md))
- `right` ([Received<TEvent>](/LaunchPad/pr-preview/pr-3746/api/rocket.surgery.launchpad.foundation.events.receiving/received-1.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record Received<TEvent>
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
