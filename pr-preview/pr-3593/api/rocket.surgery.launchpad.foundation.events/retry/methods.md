# Retry Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [Retry](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md)
- Kind: `Methods`
- Members: `8`

The event could not be handled now, and is delivered again later. The broker counts the deliveries, and moves the message to its dead-letter queue after the last one it allows.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [Retry](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md)

```csharp
public record Retry
{
    public Retry <Clone>$()
    {
        // ...
    }
}
```

<a id="deconstruct"></a>
<a id="deconstruct-timespan"></a>

## Deconstruct(TimeSpan?)

- Name: `Deconstruct(TimeSpan?)`

```csharp
public record Retry
{
    public void Deconstruct(
        out TimeSpan? Delay)
    {
        // ...
    }
}
```

## Parameters

- `Delay` (`TimeSpan?`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object?)

- Name: `Equals(object?)`
- Modifiers: `override`
- Returns: `bool`

Determines whether the specified object is equal to the current object.

```csharp
public record Retry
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

<a id="equals-retry"></a>

## Equals(Retry?)

- Name: `Equals(Retry?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record Retry
{
    public bool Equals(
        Retry? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([Retry?](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md))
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
public record Retry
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
<a id="op-equality-retry-retry"></a>

## op_Equality(Retry?, Retry?)

- Name: `op_Equality(Retry?, Retry?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Retry
{
    public static bool operator ==(
        Retry? left,
        Retry? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Retry?](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md))
- `right` ([Retry?](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md))

<a id="op-inequality"></a>
<a id="op-inequality-retry-retry"></a>

## op_Inequality(Retry?, Retry?)

- Name: `op_Inequality(Retry?, Retry?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record Retry
{
    public static bool operator !=(
        Retry? left,
        Retry? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([Retry?](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md))
- `right` ([Retry?](/LaunchPad/pr-preview/pr-3593/api/rocket.surgery.launchpad.foundation.events/retry.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record Retry
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
