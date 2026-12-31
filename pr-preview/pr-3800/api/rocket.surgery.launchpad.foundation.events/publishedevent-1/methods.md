# PublishedEvent<TEvent> Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md)
- Kind: `Methods`
- Members: `7`

One publish of an event, as every transport gets it.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md)

```csharp
public record PublishedEvent<TEvent>
{
    public PublishedEvent<TEvent> <Clone>$()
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
public record PublishedEvent<TEvent>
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

<a id="equals-publishedevent-tevent"></a>

## Equals(PublishedEvent<TEvent>)

- Name: `Equals(PublishedEvent<TEvent>)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record PublishedEvent<TEvent>
{
    public bool Equals(
        PublishedEvent<TEvent>? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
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
public record PublishedEvent<TEvent>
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
<a id="op-equality-publishedevent-tevent-publishedevent-tevent"></a>

## op_Equality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)

- Name: `op_Equality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record PublishedEvent<TEvent>
{
    public static bool operator ==(
        PublishedEvent<TEvent>? left,
        PublishedEvent<TEvent>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
- `right` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))

<a id="op-inequality"></a>
<a id="op-inequality-publishedevent-tevent-publishedevent-tevent"></a>

## op_Inequality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)

- Name: `op_Inequality(PublishedEvent<TEvent>, PublishedEvent<TEvent>)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record PublishedEvent<TEvent>
{
    public static bool operator !=(
        PublishedEvent<TEvent>? left,
        PublishedEvent<TEvent>? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))
- `right` ([PublishedEvent<TEvent>](/LaunchPad/pr-preview/pr-3800/api/rocket.surgery.launchpad.foundation.events/publishedevent-1.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record PublishedEvent<TEvent>
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
