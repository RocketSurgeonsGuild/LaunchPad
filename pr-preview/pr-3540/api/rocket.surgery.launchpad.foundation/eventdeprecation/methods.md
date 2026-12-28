# EventDeprecation Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation.md)
- Type: [EventDeprecation](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md)
- Kind: `Methods`
- Members: `7`

Says that an event is deprecated: its type is `[Obsolete]`, and may have a [DeprecatedAttribute](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/deprecatedattribute.md) with its dates.

<a id="clone"></a>

## <Clone>$

- Name: `<Clone>$`
- Returns: [EventDeprecation](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md)

```csharp
public record EventDeprecation
{
    public EventDeprecation <Clone>$()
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
public record EventDeprecation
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

<a id="equals-eventdeprecation"></a>

## Equals(EventDeprecation?)

- Name: `Equals(EventDeprecation?)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public record EventDeprecation
{
    public bool Equals(
        EventDeprecation? other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([EventDeprecation?](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md))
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
public record EventDeprecation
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
<a id="op-equality-eventdeprecation-eventdeprecation"></a>

## op_Equality(EventDeprecation?, EventDeprecation?)

- Name: `op_Equality(EventDeprecation?, EventDeprecation?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record EventDeprecation
{
    public static bool operator ==(
        EventDeprecation? left,
        EventDeprecation? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([EventDeprecation?](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md))
- `right` ([EventDeprecation?](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md))

<a id="op-inequality"></a>
<a id="op-inequality-eventdeprecation-eventdeprecation"></a>

## op_Inequality(EventDeprecation?, EventDeprecation?)

- Name: `op_Inequality(EventDeprecation?, EventDeprecation?)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public record EventDeprecation
{
    public static bool operator !=(
        EventDeprecation? left,
        EventDeprecation? right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([EventDeprecation?](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md))
- `right` ([EventDeprecation?](/LaunchPad/pr-preview/pr-3540/api/rocket.surgery.launchpad.foundation/eventdeprecation.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns a string that represents the current object.

```csharp
public record EventDeprecation
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- A string that represents the current object.
