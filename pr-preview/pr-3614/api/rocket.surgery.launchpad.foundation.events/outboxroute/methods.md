# OutboxRoute Methods

- Package: [Rocket.Surgery.LaunchPad.Foundation.Events](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events.md)
- Type: [OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md)
- Kind: `Methods`
- Members: `7`

Which event of which event host a message is.

<a id="deconstruct"></a>
<a id="deconstruct-string-string"></a>

## Deconstruct(string, string)

- Name: `Deconstruct(string, string)`

```csharp
public struct OutboxRoute
{
    public void Deconstruct(
        out string EventHost,
        out string EventName)
    {
        // ...
    }
}
```

## Parameters

- `EventHost` (`string`)
- `EventName` (`string`)

<a id="equals"></a>
<a id="equals-object"></a>

## Equals(object)

- Name: `Equals(object)`
- Modifiers: `override`
- Returns: `bool`

Indicates whether this instance and a specified object are equal.

```csharp
public struct OutboxRoute
{
    public override bool Equals(
        object obj)
    {
        // ...
    }
}
```

## Parameters

- `obj` (`object`)
  The object to compare with the current instance.

## Returns

`bool` -- `true` if `obj` and this instance are the same type and represent the same value; otherwise, `false`.

<a id="equals-outboxroute"></a>

## Equals(OutboxRoute)

- Name: `Equals(OutboxRoute)`
- Returns: `bool`

Indicates whether the current object is equal to another object of the same type.

```csharp
public struct OutboxRoute
{
    public bool Equals(
        OutboxRoute other)
    {
        // ...
    }
}
```

## Parameters

- `other` ([OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))
  An object to compare with this object.

## Returns

`bool` -- `true` if the current object is equal to the `other` parameter; otherwise, `false`.

<a id="gethashcode"></a>

## GetHashCode

- Name: `GetHashCode`
- Modifiers: `override`
- Returns: `int`

Returns the hash code for this instance.

```csharp
public struct OutboxRoute
{
    public override int GetHashCode()
    {
        // ...
    }
}
```

## Returns

`int` -- A 32-bit signed integer that is the hash code for this instance.

<a id="op-equality"></a>
<a id="op-equality-outboxroute-outboxroute"></a>

## op_Equality(OutboxRoute, OutboxRoute)

- Name: `op_Equality(OutboxRoute, OutboxRoute)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct OutboxRoute
{
    public static bool operator ==(
        OutboxRoute left,
        OutboxRoute right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))
- `right` ([OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))

<a id="op-inequality"></a>
<a id="op-inequality-outboxroute-outboxroute"></a>

## op_Inequality(OutboxRoute, OutboxRoute)

- Name: `op_Inequality(OutboxRoute, OutboxRoute)`
- Modifiers: `static`
- Returns: `bool`

```csharp
public struct OutboxRoute
{
    public static bool operator !=(
        OutboxRoute left,
        OutboxRoute right)
    {
        // ...
    }
}
```

## Parameters

- `left` ([OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))
- `right` ([OutboxRoute](/LaunchPad/pr-preview/pr-3614/api/rocket.surgery.launchpad.foundation.events/outboxroute.md))

<a id="tostring"></a>

## ToString

- Name: `ToString`
- Modifiers: `override`
- Returns: `string`

Returns the fully qualified type name of this instance.

```csharp
public struct OutboxRoute
{
    public override string ToString()
    {
        // ...
    }
}
```

## Returns

`string` -- The fully qualified type name.
