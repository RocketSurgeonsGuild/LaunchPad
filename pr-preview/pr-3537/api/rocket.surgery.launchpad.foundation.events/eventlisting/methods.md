# EventListing Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [EventListing](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md)
- Kind: `Methods`
- Members: `7`

An event as one event host lists it.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [EventListing](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md)

```csharp
public record EventListing
{
    public EventListing <Clone>$()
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
public record EventListing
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

<a id="equals-eventlisting"></a>

## Equals(EventListing?)

- Name: `Equals(EventListing?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record EventListing
{
    public bool Equals(
        EventListing? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([EventListing?](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))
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
public record EventListing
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
<a id="op-equality-eventlisting-eventlisting"></a>

## op_Equality(EventListing?, EventListing?)

- Name: `op_Equality(EventListing?, EventListing?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record EventListing
{
    public static bool operator ==(
        EventListing? left,
        EventListing? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([EventListing?](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))
- `right` ([EventListing?](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))

<a id="op-inequality"></a>
<a id="op-inequality-eventlisting-eventlisting"></a>

## op_Inequality(EventListing?, EventListing?)

- Name: `op_Inequality(EventListing?, EventListing?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record EventListing
{
    public static bool operator !=(
        EventListing? left,
        EventListing? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([EventListing?](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))
- `right` ([EventListing?](/LaunchPad/pr-preview/pr-3537/api/rocket.surgery.launchpad.foundation.events/eventlisting.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record EventListing
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
